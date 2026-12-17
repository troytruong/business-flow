using System.Text.Json;
using CmsBlazor.PublicSite.WebUI.Models;

namespace CmsBlazor.PublicSite.WebUI.Services;

// Calls PublicSite.WebApi's content/estimation endpoints as the logged-in consumer -- every
// action here requires a consumer JWT (every controller is [CmsPublicSiteAuthorize]; there
// is no anonymous read access), so every method takes that consumer's access token explicitly
// rather than caching one like PartnerTokenClient does.
public sealed class PublicSiteApiClient
{
    private readonly HttpClient _httpClient;

    public PublicSiteApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<PaginatedData<NDISSupportCategoryDto>> GetNDISSupportCategoriesAsync(
        string consumerAccessToken, int pageSize = 25, CancellationToken cancellationToken = default)
    {
        // Ascending by name -- a stable, predictable browsing order; the API's own default
        // (ModifiedDate descending) would otherwise reorder the list on every catalogue re-import.
        using var request = NewRequest(HttpMethod.Get,
            $"/api/ndissupportcategories/v1?pageSize={pageSize}&sortByField=SupportCategoryName&sortDirection=Ascending", consumerAccessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<PaginatedApiResponse<NDISSupportCategoryDto>>(JsonDefaults.Options, cancellationToken);
        return body?.Data ?? new PaginatedData<NDISSupportCategoryDto>();
    }

    public async Task<PaginatedData<NDISSupportItemDto>> GetNDISSupportItemsByCategoryNumberAsync(
        string consumerAccessToken, int supportCategoryNumber, int pageNumber = 1, int pageSize = 25,
        string? searchTerm = null, CancellationToken cancellationToken = default)
    {
        // Ascending by item number -- a stable, predictable browsing order; the API's own
        // default (ModifiedDate descending) would otherwise reorder the list on every catalogue
        // re-import.
        var query = $"?pageNumber={pageNumber}&pageSize={pageSize}&sortByField=SupportItemNumber&sortDirection=Ascending";
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query += $"&searchTerm={Uri.EscapeDataString(searchTerm)}";
        }

        using var request = NewRequest(HttpMethod.Get,
            $"/api/ndissupportitems/v1/category/{supportCategoryNumber}{query}", consumerAccessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<PaginatedApiResponse<NDISSupportItemDto>>(JsonDefaults.Options, cancellationToken);
        return body?.Data ?? new PaginatedData<NDISSupportItemDto>();
    }

    public async Task<PaginatedData<NDISSupportItemPriceRecordDto>> GetNDISSupportItemPricesByItemNumberAsync(
        string consumerAccessToken, string supportItemNumber, int pageSize = 25, CancellationToken cancellationToken = default)
    {
        using var request = NewRequest(HttpMethod.Get,
            $"/api/ndissupportitemprices/v1/item/{Uri.EscapeDataString(supportItemNumber)}?pageSize={pageSize}", consumerAccessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<PaginatedApiResponse<NDISSupportItemPriceRecordDto>>(JsonDefaults.Options, cancellationToken);
        return body?.Data ?? new PaginatedData<NDISSupportItemPriceRecordDto>();
    }

    public async Task<PaginatedData<EstimationDto>> GetMyEstimationsAsync(
        string consumerAccessToken,
        bool? isFavourite = null,
        DateTime? createdDateFrom = null,
        int pageNumber = 1,
        int pageSize = 100,
        string? jurisdiction = null,
        int? supportCategoryNumber = null,
        string? invitedEmail = null,
        string? aliasName = null,
        CancellationToken cancellationToken = default)
    {
        // Most-recently-created first -- the base search criteria's own default is ModifiedDate
        // descending, which would reorder rows whenever something about them changes (a rename, a
        // favourite toggle, a new assigned consumer), rather than keeping them in creation order.
        var query = $"?pageNumber={pageNumber}&pageSize={pageSize}&sortByField=CreatedDate&sortDirection=Descending";
        if (isFavourite.HasValue)
        {
            query += $"&isFavourite={isFavourite.Value}";
        }
        if (createdDateFrom.HasValue)
        {
            query += $"&createdDateFrom={Uri.EscapeDataString(createdDateFrom.Value.ToString("O"))}";
        }
        if (!string.IsNullOrWhiteSpace(jurisdiction))
        {
            query += $"&jurisdiction={Uri.EscapeDataString(jurisdiction)}";
        }
        if (supportCategoryNumber.HasValue)
        {
            query += $"&supportCategoryNumber={supportCategoryNumber.Value}";
        }
        if (!string.IsNullOrWhiteSpace(invitedEmail))
        {
            query += $"&invitedEmail={Uri.EscapeDataString(invitedEmail)}";
        }
        if (!string.IsNullOrWhiteSpace(aliasName))
        {
            query += $"&aliasName={Uri.EscapeDataString(aliasName)}";
        }

        using var request = NewRequest(HttpMethod.Get, $"/api/estimation/v1{query}", consumerAccessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<PaginatedApiResponse<EstimationDto>>(JsonDefaults.Options, cancellationToken);
        return body?.Data ?? new PaginatedData<EstimationDto>();
    }

    public async Task<EstimationDto?> GetEstimationByIdAsync(
        string consumerAccessToken, Guid estimationId, CancellationToken cancellationToken = default)
    {
        using var request = NewRequest(HttpMethod.Get, $"/api/estimation/v1/{estimationId}", consumerAccessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var body = await response.Content.ReadFromJsonAsync<ApiResponse<EstimationDto>>(JsonDefaults.Options, cancellationToken);
        return body?.Data;
    }

    // Unlike the other create/update calls above, a failure here has a specific, user-facing
    // reason worth showing rather than a generic "something went wrong", so this returns the
    // API's own message on failure instead of throwing -- same reasoning as
    // ShareConsumerAsync/RemoveSharedConsumerAsync below.
    public async Task<(bool Success, EstimationDto? Estimation, string? Error)> StoreEstimationAsync(
        string consumerAccessToken, List<StoreEstimationLineRequest> lines, CancellationToken cancellationToken = default)
    {
        using var request = NewRequest(HttpMethod.Post, "/api/estimation/v1", consumerAccessToken);
        request.Content = JsonContent.Create(lines, options: JsonDefaults.Options);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        return await ReadEstimationActionResultAsync(response, "Something went wrong creating that estimate.", cancellationToken);
    }

    public async Task<EstimationDto?> UpdateFavouriteAsync(
        string consumerAccessToken, Guid estimationId, bool isFavourite, CancellationToken cancellationToken = default)
    {
        using var request = NewRequest(HttpMethod.Put, $"/api/estimation/v1/{estimationId}/favourite", consumerAccessToken);
        request.Content = JsonContent.Create(new UpdateEstimationFavouriteRequest { IsFavourite = isFavourite }, options: JsonDefaults.Options);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<EstimationDto>>(JsonDefaults.Options, cancellationToken);
        return body?.Data;
    }

    public async Task<(bool Success, EstimationDto? Estimation, string? Error)> UpdateAliasNameAsync(
        string consumerAccessToken, Guid estimationId, string aliasName, CancellationToken cancellationToken = default)
    {
        using var request = NewRequest(HttpMethod.Put, $"/api/estimation/v1/{estimationId}/alias", consumerAccessToken);
        request.Content = JsonContent.Create(new UpdateEstimationAliasNameRequest { AliasName = aliasName }, options: JsonDefaults.Options);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        return await ReadEstimationActionResultAsync(response, "Something went wrong saving that name.", cancellationToken);
    }

    // Only the owning consumer can call either of these -- the API 403s anyone else's token
    // before the handler even runs. Both return the API's own validation message on failure
    // (e.g. "No consumer was found with that email.") since, unlike the boolean-result calls
    // above, the caller needs the SPECIFIC reason to show the owner, not just that it failed.
    public async Task<(bool Success, EstimationDto? Estimation, string? Error)> ShareConsumerAsync(
        string consumerAccessToken, Guid estimationId, string consumerEmail, CancellationToken cancellationToken = default)
    {
        using var request = NewRequest(HttpMethod.Post, $"/api/estimation/v1/{estimationId}/shared-consumers", consumerAccessToken);
        request.Content = JsonContent.Create(new ShareConsumerToEstimationRequestDto { ConsumerEmail = consumerEmail }, options: JsonDefaults.Options);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        return await ReadEstimationActionResultAsync(response, "Something went wrong assigning that consumer.", cancellationToken);
    }

    public async Task<(bool Success, EstimationDto? Estimation, string? Error)> RemoveSharedConsumerAsync(
        string consumerAccessToken, Guid estimationId, Guid sharedConsumerId, CancellationToken cancellationToken = default)
    {
        using var request = NewRequest(HttpMethod.Delete, $"/api/estimation/v1/{estimationId}/shared-consumers/{sharedConsumerId}", consumerAccessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        return await ReadEstimationActionResultAsync(response, "Something went wrong removing that consumer.", cancellationToken);
    }

    // Only meaningful for a still-pending row -- see InviteSharedConsumerCommandHandler.
    // Repeatable: calling this again for the same row just resends the same email.
    public async Task<(bool Success, EstimationDto? Estimation, string? Error)> InviteSharedConsumerAsync(
        string consumerAccessToken, Guid estimationId, Guid sharedConsumerId, CancellationToken cancellationToken = default)
    {
        using var request = NewRequest(HttpMethod.Post, $"/api/estimation/v1/{estimationId}/shared-consumers/{sharedConsumerId}/invite", consumerAccessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        return await ReadEstimationActionResultAsync(response, "Something went wrong sending that invite.", cancellationToken);
    }

    // Anonymous -- called from the /estimate-invite/decline page reached via the invite email's
    // "remove yourself" link, so there's no consumer access token to attach.
    public async Task<(bool Success, string? Error)> DeclineEstimationInviteAsync(
        string inviteToken, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/estimation/v1/shared-consumers/decline?token={Uri.EscapeDataString(inviteToken)}");
        using var response = await _httpClient.SendAsync(request, cancellationToken);

        if (response.IsSuccessStatusCode)
        {
            return (true, null);
        }

        var raw = await response.Content.ReadAsStringAsync(cancellationToken);
        return (false, ApiProblem.Parse(raw)?.ToMessage() ?? "This invite link is invalid or has already been used.");
    }

    // Success is the ApiResponse<T> envelope; a failure is an ApiProblem (or, defensively, any body
    // at all) -- so the body is read as a string first and parsed by which it is.
    private static async Task<(bool Success, EstimationDto? Estimation, string? Error)> ReadEstimationActionResultAsync(
        HttpResponseMessage response, string fallbackError, CancellationToken cancellationToken)
    {
        var raw = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return (false, null, ApiProblem.Parse(raw)?.ToMessage() ?? fallbackError);
        }

        var body = string.IsNullOrWhiteSpace(raw) ? null : JsonSerializer.Deserialize<ApiResponse<EstimationDto>>(raw, JsonDefaults.Options);
        return (true, body?.Data, null);
    }

    // Get-or-create on the API side -- safe to call even if an export already exists (returns
    // the existing one rather than regenerating).
    public async Task<EstimationExportDto?> ExportEstimationAsync(
        string consumerAccessToken, Guid estimationId, CancellationToken cancellationToken = default)
    {
        using var request = NewRequest(HttpMethod.Post, $"/api/estimation/v1/{estimationId}/export", consumerAccessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var body = await response.Content.ReadFromJsonAsync<ApiResponse<EstimationExportDto>>(JsonDefaults.Options, cancellationToken);
        return body?.Data;
    }

    // Owner-only, separate from the get-or-create ExportEstimationAsync above -- resets an
    // existing export back to Pending and re-enqueues it. Null means the request failed (no
    // export existed yet, one is already in progress, or the caller isn't the owner) -- the
    // server's specific reason isn't surfaced here, matching ExportEstimationAsync's own contract.
    public async Task<EstimationExportDto?> RegenerateEstimationExportAsync(
        string consumerAccessToken, Guid estimationId, CancellationToken cancellationToken = default)
    {
        using var request = NewRequest(HttpMethod.Post, $"/api/estimation/v1/{estimationId}/export/regenerate", consumerAccessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var body = await response.Content.ReadFromJsonAsync<ApiResponse<EstimationExportDto>>(JsonDefaults.Options, cancellationToken);
        return body?.Data;
    }

    // Null means "no export generated yet" (404) -- used to decide whether to show an Export
    // button or a Download link, not treated as an error.
    public async Task<EstimationExportDto?> GetEstimationExportAsync(
        string consumerAccessToken, Guid estimationId, CancellationToken cancellationToken = default)
    {
        using var request = NewRequest(HttpMethod.Get, $"/api/estimation/v1/{estimationId}/export", consumerAccessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var body = await response.Content.ReadFromJsonAsync<ApiResponse<EstimationExportDto>>(JsonDefaults.Options, cancellationToken);
        return body?.Data;
    }

    public async Task<byte[]?> DownloadEstimationExportAsync(
        string consumerAccessToken, Guid estimationId, CancellationToken cancellationToken = default)
    {
        using var request = NewRequest(HttpMethod.Get, $"/api/estimation/v1/{estimationId}/export/download", consumerAccessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content.ReadAsByteArrayAsync(cancellationToken);
    }

    public async Task<ConsumerProfileDto?> GetMyConsumerProfileAsync(
        string consumerAccessToken, CancellationToken cancellationToken = default)
    {
        using var request = NewRequest(HttpMethod.Get, "/api/consumerprofile/v1", consumerAccessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var body = await response.Content.ReadFromJsonAsync<ApiResponse<ConsumerProfileDto>>(JsonDefaults.Options, cancellationToken);
        return body?.Data;
    }

    // A failure here has a specific, user-facing reason worth showing (e.g. "FullName is
    // required."), so this returns the API's own message on failure instead of throwing -- same
    // reasoning as ShareConsumerAsync above.
    public async Task<(bool Success, ConsumerProfileDto? Profile, string? Error)> UpdateMyConsumerProfileAsync(
        string consumerAccessToken, string fullName, CancellationToken cancellationToken = default)
    {
        using var request = NewRequest(HttpMethod.Put, "/api/consumerprofile/v1", consumerAccessToken);
        request.Content = JsonContent.Create(new UpdateConsumerProfileRequestDto { FullName = fullName }, options: JsonDefaults.Options);
        using var response = await _httpClient.SendAsync(request, cancellationToken);

        var raw = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return (false, null, ApiProblem.Parse(raw)?.ToMessage() ?? "Something went wrong saving your profile.");
        }

        var body = string.IsNullOrWhiteSpace(raw) ? null : JsonSerializer.Deserialize<ApiResponse<ConsumerProfileDto>>(raw, JsonDefaults.Options);
        return (true, body?.Data, null);
    }

    // ── Credits: what an estimation costs and what the consumer has ─────

    // Null when estimations can't be created right now (the API answers 404).
    public async Task<EstimationPriceDto?> GetEstimationPriceAsync(
        string consumerAccessToken, CancellationToken cancellationToken = default)
    {
        using var request = NewRequest(HttpMethod.Get, "/api/products/v1/estimation", consumerAccessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var body = await response.Content.ReadFromJsonAsync<ApiResponse<EstimationPriceDto>>(JsonDefaults.Options, cancellationToken);
        return body?.Data;
    }

    public async Task<MyCreditDto?> GetMyCreditAsync(
        string consumerAccessToken, CancellationToken cancellationToken = default)
    {
        using var request = NewRequest(HttpMethod.Get, "/api/credits/v1/mine", consumerAccessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var body = await response.Content.ReadFromJsonAsync<ApiResponse<MyCreditDto>>(JsonDefaults.Options, cancellationToken);
        return body?.Data;
    }

    // The consumer's own campaign rewards, Pending or Granted, newest first.
    public async Task<List<MyRewardDto>> GetMyRewardsAsync(
        string consumerAccessToken, CancellationToken cancellationToken = default)
    {
        using var request = NewRequest(HttpMethod.Get, $"/api/campaigns/v1/mine?pageSize={ListPageSize}", consumerAccessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return [];
        }

        var body = await response.Content.ReadFromJsonAsync<PaginatedApiResponse<MyRewardDto>>(JsonDefaults.Options, cancellationToken);
        return body?.Data?.Items ?? [];
    }

    public async Task<List<MyCreditHistoryDto>> GetMyCreditHistoryAsync(
        string consumerAccessToken, CancellationToken cancellationToken = default)
    {
        using var request = NewRequest(HttpMethod.Get, $"/api/credits/v1/mine/history?pageSize={ListPageSize}", consumerAccessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return [];
        }

        var body = await response.Content.ReadFromJsonAsync<PaginatedApiResponse<MyCreditHistoryDto>>(JsonDefaults.Options, cancellationToken);
        return body?.Data?.Items ?? [];
    }

    // ── Buying credits, and the consumer's own payment methods ─────────

    // Null when no credit option is on sale (the API answers 404).
    public async Task<CreditOfferDto?> GetCreditOfferAsync(
        string consumerAccessToken, CancellationToken cancellationToken = default)
    {
        using var request = NewRequest(HttpMethod.Get, "/api/products/v1/credit", consumerAccessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var body = await response.Content.ReadFromJsonAsync<ApiResponse<CreditOfferDto>>(JsonDefaults.Options, cancellationToken);
        return body?.Data;
    }

    public async Task<List<CreditPurchaseDto>> GetMyCreditPurchasesAsync(
        string consumerAccessToken, CancellationToken cancellationToken = default)
    {
        using var request = NewRequest(HttpMethod.Get, $"/api/credits/v1/mine/purchases?pageSize={ListPageSize}", consumerAccessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return [];
        }

        var body = await response.Content.ReadFromJsonAsync<PaginatedApiResponse<CreditPurchaseDto>>(JsonDefaults.Options, cancellationToken);
        return body?.Data?.Items ?? [];
    }

    // Created Pending: the credits arrive once an administrator confirms the payment. A refusal
    // (e.g. an inactive payment method) has a reason worth showing, so it comes back as the API's
    // message instead of throwing.
    public Task<(bool Success, CreditPurchaseDto? Purchase, string? Error)> PurchaseCreditsAsync(
        string consumerAccessToken, Guid paymentMethodId, Guid? variantId, string currencyCode, decimal points, CancellationToken cancellationToken = default)
    {
        var request = NewRequest(HttpMethod.Post, "/api/credits/v1/purchase", consumerAccessToken);
        request.Content = JsonContent.Create(new { paymentMethodId, variantId, currencyCode, points }, options: JsonDefaults.Options);
        return SendForResultAsync<CreditPurchaseDto>(request, "Something went wrong buying credits.", cancellationToken);
    }

    public async Task<List<MyPaymentMethodDto>> GetMyPaymentMethodsAsync(
        string consumerAccessToken, CancellationToken cancellationToken = default)
    {
        using var request = NewRequest(HttpMethod.Get, $"/api/paymentmethods/v1?pageSize={ListPageSize}", consumerAccessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return [];
        }

        var body = await response.Content.ReadFromJsonAsync<PaginatedApiResponse<MyPaymentMethodDto>>(JsonDefaults.Options, cancellationToken);
        return body?.Data?.Items ?? [];
    }

    public Task<(bool Success, MyPaymentMethodDto? PaymentMethod, string? Error)> CreateMyPaymentMethodAsync(
        string consumerAccessToken, string paymentType, string displayName, CancellationToken cancellationToken = default)
    {
        var request = NewRequest(HttpMethod.Post, "/api/paymentmethods/v1", consumerAccessToken);
        request.Content = JsonContent.Create(new { paymentType, displayName }, options: JsonDefaults.Options);
        return SendForResultAsync<MyPaymentMethodDto>(request, "Something went wrong adding the payment method.", cancellationToken);
    }

    public Task<(bool Success, MyPaymentMethodDto? PaymentMethod, string? Error)> DeleteMyPaymentMethodAsync(
        string consumerAccessToken, Guid id, CancellationToken cancellationToken = default)
        => SendForResultAsync<MyPaymentMethodDto>(
            NewRequest(HttpMethod.Delete, $"/api/paymentmethods/v1/{id}", consumerAccessToken),
            "Something went wrong removing the payment method.",
            cancellationToken);

    // Sends (and disposes) the request; the API's own message on failure, else the fallback.
    private async Task<(bool Success, T? Data, string? Error)> SendForResultAsync<T>(
        HttpRequestMessage request, string fallbackError, CancellationToken cancellationToken) where T : class
    {
        using (request)
        {
            using var response = await _httpClient.SendAsync(request, cancellationToken);
            var raw = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return (false, null, ApiProblem.Parse(raw)?.ToMessage() ?? fallbackError);
            }

            ApiResponse<T>? body = null;
            try
            {
                body = string.IsNullOrWhiteSpace(raw) ? null : JsonSerializer.Deserialize<ApiResponse<T>>(raw, JsonDefaults.Options);
            }
            catch (JsonException)
            {
            }

            return (true, body?.Data, null);
        }
    }

    // The API pages every list. A list this site shows whole (the consumer's own rewards, ledger,
    // purchases and payment methods) is read as one page of up to ListPageSize rows, newest first.
    private const int ListPageSize = 500;

    private static HttpRequestMessage NewRequest(HttpMethod method, string path, string consumerAccessToken)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", consumerAccessToken);
        return request;
    }
}
