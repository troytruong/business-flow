using CmsBlazor.BackOffice.WebUI.Models;

namespace CmsBlazor.BackOffice.WebUI.Services;

// Calls BackOffice.WebApi's admin endpoints as the logged-in admin -- every action here requires
// an admin JWT with the appropriate role, so every method takes that admin's access token
// explicitly rather than caching one like PartnerTokenClient does.
public sealed class BackOfficeApiClient
{
    private readonly HttpClient _httpClient;

    public BackOfficeApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    // ── Pages ──────────────────────────────────────────────────────────────

    public Task<PaginatedData<PageDto>> GetPagesAsync(string token, int pageSize = 50, CancellationToken ct = default)
        => GetPaginatedAsync<PageDto>(token, $"/api/pages/v1?pageSize={pageSize}", ct);

    public Task<PageDto?> GetPageByIdAsync(string token, Guid id, CancellationToken ct = default)
        => GetSingleAsync<PageDto>(token, $"/api/pages/v1/{id}", ct);

    public Task<PageDto?> CreatePageAsync(string token, CreatePageRequestDto request, CancellationToken ct = default)
        => PostAsync<PageDto>(token, "/api/pages/v1", request, ct);

    public Task<PageDto?> UpdatePageAsync(string token, Guid id, UpdatePageRequestDto request, CancellationToken ct = default)
        => PutAsync<PageDto>(token, $"/api/pages/v1/{id}", request, ct);

    public Task DeletePageAsync(string token, Guid id, CancellationToken ct = default)
        => DeleteAsync(token, $"/api/pages/v1/{id}", ct);

    // ── Partners ───────────────────────────────────────────────────────────

    public Task<PaginatedData<PartnerDto>> GetPartnersAsync(string token, int pageSize = 50, CancellationToken ct = default)
        => GetPaginatedAsync<PartnerDto>(token, $"/api/partners/v1?pageSize={pageSize}", ct);

    public Task<PartnerCredentialDto?> CreatePartnerAsync(string token, CreatePartnerRequestDto request, CancellationToken ct = default)
        => PostAsync<PartnerCredentialDto>(token, "/api/partners/v1", request, ct);

    public Task<PartnerCredentialDto?> RotatePartnerSecretAsync(string token, string partnerId, RotatePartnerSecretRequestDto request, CancellationToken ct = default)
        => PostAsync<PartnerCredentialDto>(token, $"/api/partners/v1/{Uri.EscapeDataString(partnerId)}/rotate", request, ct);

    public Task<PartnerDto?> SetPartnerStatusAsync(string token, string partnerId, bool isActive, CancellationToken ct = default)
        => PostAsync<PartnerDto>(token, $"/api/partners/v1/{Uri.EscapeDataString(partnerId)}/status", new SetPartnerStatusRequestDto { IsActive = isActive }, ct);

    public Task DeletePartnerAsync(string token, string partnerId, CancellationToken ct = default)
        => DeleteAsync(token, $"/api/partners/v1/{Uri.EscapeDataString(partnerId)}", ct);

    // ── Users ──────────────────────────────────────────────────────────────

    public Task<PaginatedData<UserDto>> GetUsersAsync(string token, int pageSize = 50, CancellationToken ct = default)
        => GetPaginatedAsync<UserDto>(token, $"/api/users/v1?pageSize={pageSize}", ct);

    public Task<UserDto?> CreateUserAsync(string token, CreateUserRequestDto request, CancellationToken ct = default)
        => PostAsync<UserDto>(token, "/api/users/v1", request, ct);

    public Task DeleteUserAsync(string token, Guid id, CancellationToken ct = default)
        => DeleteAsync(token, $"/api/users/v1/{id}", ct);

    // ── Consumers ──────────────────────────────────────────────────────────

    public Task<PaginatedData<ConsumerDto>> GetConsumersAsync(string token, int pageSize = 50, CancellationToken ct = default)
        => GetPaginatedAsync<ConsumerDto>(token, $"/api/consumers/v1?pageSize={pageSize}", ct);

    // Unlike the list rows from GetConsumersAsync, this includes ConsumerDto.Consents (current
    // status per consent type) -- fetch this when opening the detail view rather than reusing the
    // row already in memory.
    public Task<ConsumerDto?> GetConsumerByIdAsync(string token, Guid consumerId, CancellationToken ct = default)
        => GetSingleAsync<ConsumerDto>(token, $"/api/consumers/v1/{consumerId}", ct);

    public Task<ConsumerDto?> ResetConsumerPasswordAsync(string token, Guid consumerId, string newPassword, CancellationToken ct = default)
        => PostAsync<ConsumerDto>(token, $"/api/consumers/v1/{consumerId}/reset-password", new ResetConsumerPasswordRequestDto { NewPassword = newPassword }, ct);

    public Task<ConsumerDto?> SetConsumerRoleAsync(string token, Guid consumerId, string role, CancellationToken ct = default)
        => PutAsync<ConsumerDto>(token, $"/api/consumers/v1/{consumerId}/role", new SetConsumerRoleRequestDto { Role = role }, ct);

    // The full change-over-time log, merged across both consent types -- separate from
    // ConsumerDto.Consents (current status only).
    public async Task<List<ConsumerConsentHistoryDto>> GetConsumerConsentHistoryAsync(string token, Guid consumerId, CancellationToken ct = default)
        => await GetListAsync<ConsumerConsentHistoryDto>(token, $"/api/consumers/v1/{consumerId}/consents/history", ct);

    // Balance 0 for a consumer who's never had a transaction, not an error -- see
    // GetConsumerCreditQueryHandler.
    public Task<ConsumerCreditDto?> GetConsumerCreditAsync(string token, Guid consumerId, CancellationToken ct = default)
        => GetSingleAsync<ConsumerCreditDto>(token, $"/api/consumers/v1/{consumerId}/credits", ct);

    public async Task<List<ConsumerCreditHistoryDto>> GetConsumerCreditHistoryAsync(string token, Guid consumerId, CancellationToken ct = default)
        => await GetListAsync<ConsumerCreditHistoryDto>(token, $"/api/consumers/v1/{consumerId}/credits/history", ct);

    // ── Transactions / deposits ───────────────────────────────────────────

    // A consumer's own methods -- what they pay for credits with.
    public async Task<List<PaymentMethodDto>> GetPaymentMethodsAsync(string token, Guid consumerId, CancellationToken ct = default)
        => await GetListAsync<PaymentMethodDto>(token, $"/api/paymentmethods/v1/consumers/{consumerId}", ct);

    // consumerId is ignored by the API when ownerType is "BackOfficeUser" -- such a method always
    // belongs to the calling admin.
    public Task<PaymentMethodDto?> CreatePaymentMethodAsync(string token, string ownerType, Guid consumerId, string paymentType, string displayName, CancellationToken ct = default)
        => PostAsync<PaymentMethodDto>(token, "/api/paymentmethods/v1",
            new { ownerType, consumerId, paymentType, displayName }, ct);

    // A credit sale: Points of a Credit variant (null = its default) to any consumer, paid from the
    // calling admin's own budget in the chosen currency (the variant's price in it). Created Pending,
    // with the price held.
    public Task<TransactionDto?> SellCreditsAsync(string token, Guid consumerId, Guid? variantId, string currencyCode, decimal points, CancellationToken ct = default)
        => PostAsync<TransactionDto>(token, "/api/transactions/v1/deposit",
            new SellCreditsRequestDto { ToPartyId = consumerId, VariantId = variantId, CurrencyCode = currencyCode, Points = points }, ct);

    public Task<TransactionDto?> UpdateTransactionStatusAsync(string token, Guid transactionId, string status, CancellationToken ct = default)
        => PutAsync<TransactionDto>(token, $"/api/transactions/v1/{transactionId}/status",
            new UpdateTransactionStatusRequestDto { Status = status }, ct);

    // Matches the party on EITHER side of the transaction -- sent as well as received.
    public async Task<List<TransactionDto>> GetTransactionsAsync(string token, Guid partyId, CancellationToken ct = default)
        => await GetListAsync<TransactionDto>(token, $"/api/transactions/v1?partyId={partyId}", ct);

    // ── Budgets: every back-office account's own, in real currencies ──────

    // The caller's own budget -- the API resolves who from the token.
    public Task<BudgetDto?> GetMyBudgetAsync(string token, CancellationToken ct = default)
        => GetSingleAsync<BudgetDto>(token, "/api/budgets/v1/mine", ct);

    // What a budget can hold: every active real currency.
    public async Task<List<CurrencyDto>> GetBudgetCurrenciesAsync(string token, CancellationToken ct = default)
        => await GetListAsync<CurrencyDto>(token, "/api/budgets/v1/currencies", ct);

    public Task<BudgetDto?> AddMyBudgetCurrencyAsync(string token, string currencyCode, CancellationToken ct = default)
        => PostAsync<BudgetDto>(token, "/api/budgets/v1/mine/currencies", new { currencyCode }, ct);

    // Only while that balance is empty; its history stays.
    public Task RemoveMyBudgetCurrencyAsync(string token, string currencyCode, CancellationToken ct = default)
        => DeleteAsync(token, $"/api/budgets/v1/mine/currencies/{Uri.EscapeDataString(currencyCode)}", ct);

    public async Task<List<BudgetHistoryDto>> GetMyBudgetHistoryAsync(string token, CancellationToken ct = default)
        => await GetListAsync<BudgetHistoryDto>(token, "/api/budgets/v1/mine/history", ct);

    // The caller's own deposits, Pending ones included.
    public async Task<List<TransactionDto>> GetMyBudgetDepositsAsync(string token, CancellationToken ct = default)
        => await GetListAsync<TransactionDto>(token, "/api/budgets/v1/mine/deposits", ct);

    // Money in from outside, with one of the caller's own methods; counts once an admin completes it.
    public Task<TransactionDto?> CreateBudgetDepositAsync(string token, CreateBudgetDepositRequestDto request, CancellationToken ct = default)
        => PostAsync<TransactionDto>(token, "/api/budgets/v1/mine/deposits", request, ct);

    public async Task<List<PaymentMethodDto>> GetMyBudgetPaymentMethodsAsync(string token, CancellationToken ct = default)
        => await GetListAsync<PaymentMethodDto>(token, "/api/budgets/v1/mine/payment-methods", ct);

    public Task<PaymentMethodDto?> CreateMyBudgetPaymentMethodAsync(string token, string paymentType, string displayName, CancellationToken ct = default)
        => PostAsync<PaymentMethodDto>(token, "/api/budgets/v1/mine/payment-methods", new { paymentType, displayName }, ct);

    public Task DeleteMyBudgetPaymentMethodAsync(string token, Guid id, CancellationToken ct = default)
        => DeleteAsync(token, $"/api/budgets/v1/mine/payment-methods/{id}", ct);

    // ── Campaigns: rules that reward consumers, paid from the funder's budget ──

    public Task<CampaignCatalogueDto?> GetCampaignCatalogueAsync(string token, CancellationToken ct = default)
        => GetSingleAsync<CampaignCatalogueDto>(token, "/api/campaigns/v1/catalogue", ct);

    public async Task<List<CampaignDto>> GetCampaignsAsync(string token, CancellationToken ct = default)
        => await GetListAsync<CampaignDto>(token, "/api/campaigns/v1", ct);

    public Task<CampaignDto?> GetCampaignAsync(string token, Guid id, CancellationToken ct = default)
        => GetSingleAsync<CampaignDto>(token, $"/api/campaigns/v1/{id}", ct);

    // A Draft, funded by the caller.
    public Task<CampaignDto?> CreateCampaignAsync(string token, CampaignRequestDto request, CancellationToken ct = default)
        => PostAsync<CampaignDto>(token, "/api/campaigns/v1", request, ct);

    public Task<CampaignDto?> UpdateCampaignAsync(string token, Guid id, CampaignRequestDto request, CancellationToken ct = default)
        => PutAsync<CampaignDto>(token, $"/api/campaigns/v1/{id}", request, ct);

    public Task DeleteCampaignAsync(string token, Guid id, CancellationToken ct = default)
        => DeleteAsync(token, $"/api/campaigns/v1/{id}", ct);

    public Task<CampaignDto?> CreateCampaignRuleAsync(string token, Guid campaignId, SaveCampaignRuleRequestDto request, CancellationToken ct = default)
        => PostAsync<CampaignDto>(token, $"/api/campaigns/v1/{campaignId}/rules", request, ct);

    public Task<CampaignDto?> UpdateCampaignRuleAsync(string token, Guid campaignId, Guid ruleId, SaveCampaignRuleRequestDto request, CancellationToken ct = default)
        => PutAsync<CampaignDto>(token, $"/api/campaigns/v1/{campaignId}/rules/{ruleId}", request, ct);

    public Task DeleteCampaignRuleAsync(string token, Guid campaignId, Guid ruleId, CancellationToken ct = default)
        => DeleteAsync(token, $"/api/campaigns/v1/{campaignId}/rules/{ruleId}", ct);

    // action: activate, pause, resume or end.
    public Task<CampaignDto?> ChangeCampaignStatusAsync(string token, Guid id, string action, CancellationToken ct = default)
        => PostAsync<CampaignDto>(token, $"/api/campaigns/v1/{id}/{action}", new { }, ct);

    public Task<CampaignDto?> CloneCampaignAsync(string token, Guid id, string code, CancellationToken ct = default)
        => PostAsync<CampaignDto>(token, $"/api/campaigns/v1/{id}/clone", new { code }, ct);

    public Task<PaginatedData<RewardRedemptionDto>> GetCampaignRedemptionsAsync(string token, Guid campaignId, string? status, CancellationToken ct = default)
        => GetPaginatedAsync<RewardRedemptionDto>(token,
            $"/api/campaigns/v1/{campaignId}/redemptions?pageSize=100{(string.IsNullOrEmpty(status) ? "" : $"&status={Uri.EscapeDataString(status)}")}", ct);

    public Task<RewardRedemptionDto?> CancelRewardRedemptionAsync(string token, Guid campaignId, Guid redemptionId, CancellationToken ct = default)
        => PostAsync<RewardRedemptionDto>(token, $"/api/campaigns/v1/{campaignId}/redemptions/{redemptionId}/cancel", new { }, ct);

    // "Process now".
    public Task<CampaignRunDto?> RunCampaignsAsync(string token, CancellationToken ct = default)
        => PostAsync<CampaignRunDto>(token, "/api/campaigns/v1/process", new { }, ct);

    // ── Product catalogue: currencies, unit types, product types, attributes ──

    public async Task<List<CurrencyDto>> GetCurrenciesAsync(string token, CancellationToken ct = default)
        => await GetListAsync<CurrencyDto>(token, "/api/currencies/v1", ct);

    public Task<CurrencyDto?> CreateCurrencyAsync(string token, CurrencyRequestDto request, CancellationToken ct = default)
        => PostAsync<CurrencyDto>(token, "/api/currencies/v1", request, ct);

    public Task<CurrencyDto?> UpdateCurrencyAsync(string token, Guid id, CurrencyRequestDto request, CancellationToken ct = default)
        => PutAsync<CurrencyDto>(token, $"/api/currencies/v1/{id}", request, ct);

    public async Task<List<UnitTypeDto>> GetUnitTypesAsync(string token, CancellationToken ct = default)
        => await GetListAsync<UnitTypeDto>(token, "/api/unittypes/v1", ct);

    public Task<UnitTypeDto?> CreateUnitTypeAsync(string token, NamedCodeRequestDto request, CancellationToken ct = default)
        => PostAsync<UnitTypeDto>(token, "/api/unittypes/v1", request, ct);

    public Task<UnitTypeDto?> UpdateUnitTypeAsync(string token, Guid id, NamedCodeRequestDto request, CancellationToken ct = default)
        => PutAsync<UnitTypeDto>(token, $"/api/unittypes/v1/{id}", request, ct);

    public async Task<List<ProductTypeDto>> GetProductTypesAsync(string token, CancellationToken ct = default)
        => await GetListAsync<ProductTypeDto>(token, "/api/producttypes/v1", ct);

    public Task<ProductTypeDto?> CreateProductTypeAsync(string token, ProductTypeRequestDto request, CancellationToken ct = default)
        => PostAsync<ProductTypeDto>(token, "/api/producttypes/v1", request, ct);

    public Task<ProductTypeDto?> UpdateProductTypeAsync(string token, Guid id, ProductTypeRequestDto request, CancellationToken ct = default)
        => PutAsync<ProductTypeDto>(token, $"/api/producttypes/v1/{id}", request, ct);

    public async Task<List<AttributeDto>> GetAttributesAsync(string token, CancellationToken ct = default)
        => await GetListAsync<AttributeDto>(token, "/api/attributes/v1", ct);

    public Task<AttributeDto?> CreateAttributeAsync(string token, NamedCodeRequestDto request, CancellationToken ct = default)
        => PostAsync<AttributeDto>(token, "/api/attributes/v1", request, ct);

    public Task<AttributeDto?> UpdateAttributeAsync(string token, Guid id, NamedCodeRequestDto request, CancellationToken ct = default)
        => PutAsync<AttributeDto>(token, $"/api/attributes/v1/{id}", request, ct);

    // ── Products, variants and prices (every change answers with the whole product) ──

    public async Task<List<ProductDto>> GetProductsAsync(string token, CancellationToken ct = default)
        => await GetListAsync<ProductDto>(token, "/api/products/v1", ct);

    public Task<ProductDto?> GetProductAsync(string token, Guid id, CancellationToken ct = default)
        => GetSingleAsync<ProductDto>(token, $"/api/products/v1/{id}", ct);

    public Task<ProductDto?> CreateProductAsync(string token, CreateProductRequestDto request, CancellationToken ct = default)
        => PostAsync<ProductDto>(token, "/api/products/v1", request, ct);

    public Task<ProductDto?> UpdateProductAsync(string token, Guid id, UpdateProductRequestDto request, CancellationToken ct = default)
        => PutAsync<ProductDto>(token, $"/api/products/v1/{id}", request, ct);

    public Task<ProductDto?> AssignProductAttributeAsync(string token, Guid productId, Guid attributeId, CancellationToken ct = default)
        => PostAsync<ProductDto>(token, $"/api/products/v1/{productId}/attributes", new { attributeId }, ct);

    public async Task RemoveProductAttributeAsync(string token, Guid productId, Guid attributeId, CancellationToken ct = default)
        => await DeleteAsync(token, $"/api/products/v1/{productId}/attributes/{attributeId}", ct);

    public Task<ProductDto?> CreateVariantAsync(string token, Guid productId, CreateVariantRequestDto request, CancellationToken ct = default)
        => PostAsync<ProductDto>(token, $"/api/products/v1/{productId}/variants", request, ct);

    public Task<ProductDto?> UpdateVariantAsync(string token, Guid productId, Guid variantId, UpdateVariantRequestDto request, CancellationToken ct = default)
        => PutAsync<ProductDto>(token, $"/api/products/v1/{productId}/variants/{variantId}", request, ct);

    // Closes the variant's current price in that currency and opens this one.
    public Task<ProductDto?> SetVariantPriceAsync(string token, Guid productId, Guid variantId, Guid currencyId, decimal amount, CancellationToken ct = default)
        => PostAsync<ProductDto>(token, $"/api/products/v1/{productId}/variants/{variantId}/prices", new { currencyId, amount }, ct);

    // Stops selling the variant in that currency (its current price there is closed).
    public Task RemoveVariantPriceAsync(string token, Guid productId, Guid variantId, Guid currencyId, CancellationToken ct = default)
        => DeleteAsync(token, $"/api/products/v1/{productId}/variants/{variantId}/prices/{currencyId}", ct);

    public async Task<List<VariantPriceDto>> GetVariantPricesAsync(string token, Guid productId, Guid variantId, CancellationToken ct = default)
        => await GetListAsync<VariantPriceDto>(token, $"/api/products/v1/{productId}/variants/{variantId}/prices", ct);

    // ── Support catalogue (categories/groups/items/prices) ────────────────

    public Task<PaginatedData<NDISSupportCategoryDto>> GetNDISSupportCategoriesAsync(string token, int pageSize = 1, CancellationToken ct = default)
        => GetPaginatedAsync<NDISSupportCategoryDto>(token, $"/api/ndissupportcategories/v1?pageSize={pageSize}", ct);

    public Task<PaginatedData<NDISRegistrationGroupDto>> GetNDISRegistrationGroupsAsync(string token, int pageSize = 200, CancellationToken ct = default)
        => GetPaginatedAsync<NDISRegistrationGroupDto>(token, $"/api/ndisregistrationgroups/v1?pageSize={pageSize}", ct);

    public Task<PaginatedData<NDISSupportItemDto>> GetNDISSupportItemsAsync(
        string token,
        int pageNumber = 1,
        int pageSize = 25,
        string? searchTerm = null,
        Guid? ndisSupportCategoryId = null,
        Guid? ndisRegistrationGroupId = null,
        CancellationToken ct = default)
    {
        var query = $"/api/ndissupportitems/v1?pageNumber={pageNumber}&pageSize={pageSize}";
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query += $"&searchTerm={Uri.EscapeDataString(searchTerm)}";
        }
        if (ndisSupportCategoryId.HasValue)
        {
            query += $"&ndisSupportCategoryId={ndisSupportCategoryId}";
        }
        if (ndisRegistrationGroupId.HasValue)
        {
            query += $"&ndisRegistrationGroupId={ndisRegistrationGroupId}";
        }

        return GetPaginatedAsync<NDISSupportItemDto>(token, query, ct);
    }

    public Task<PaginatedData<NDISSupportItemPriceDto>> GetNDISSupportItemPricesAsync(string token, Guid ndisSupportItemId, CancellationToken ct = default)
        => GetPaginatedAsync<NDISSupportItemPriceDto>(token, $"/api/ndissupportitemprices/v1?ndisSupportItemId={ndisSupportItemId}&pageSize=25", ct);

    // ── NDIS Support Catalogue imports ─────────────────────────────────────

    public Task<PaginatedData<NDISSupportCatalogueImportDto>> GetNDISSupportCatalogueImportsAsync(string token, int pageSize = 50, CancellationToken ct = default)
        => GetPaginatedAsync<NDISSupportCatalogueImportDto>(token, $"/api/ndissupportcatalogueimports/v1?pageSize={pageSize}", ct);

    // Upload only stores the file and enqueues a Hangfire background job -- the returned row's
    // Status starts at "Pending"/"Processing"; poll GetNDISSupportCatalogueImportsAsync afterward to
    // see it progress to "Completed"/"Failed".
    public async Task<NDISSupportCatalogueImportDto?> UploadNDISSupportCatalogueImportAsync(
        string token, Stream fileStream, string fileName, string contentType, CancellationToken ct = default)
    {
        using var request = NewRequest(HttpMethod.Post, "/api/ndissupportcatalogueimports/v1", token);
        using var content = new MultipartFormDataContent();
        using var streamContent = new StreamContent(fileStream);
        streamContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(contentType);
        content.Add(streamContent, "file", fileName);
        request.Content = content;

        using var response = await _httpClient.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync(ct);
            throw new BackOfficeApiException((int)response.StatusCode, errorBody);
        }
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<NDISSupportCatalogueImportDto>>(JsonDefaults.Options, ct);
        return body is null ? default : body.Data;
    }

    // ── Shared plumbing ────────────────────────────────────────────────────

    private async Task<PaginatedData<T>> GetPaginatedAsync<T>(string token, string path, CancellationToken ct)
    {
        using var request = NewRequest(HttpMethod.Get, path, token);
        using var response = await _httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<PaginatedApiResponse<T>>(JsonDefaults.Options, ct);
        return body?.Data ?? new PaginatedData<T>();
    }

    // The API pages every list. A list this UI shows whole (pickers, ledgers, a consumer's methods) is
    // read as one page of up to ListPageSize rows, in the API's own default order; empty on a 404.
    private const int ListPageSize = 500;

    private async Task<List<T>> GetListAsync<T>(string token, string path, CancellationToken ct)
    {
        using var request = NewRequest(HttpMethod.Get, $"{path}{(path.Contains('?') ? '&' : '?')}pageSize={ListPageSize}", token);
        using var response = await _httpClient.SendAsync(request, ct);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return [];
        }
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<PaginatedApiResponse<T>>(JsonDefaults.Options, ct);
        return body?.Data?.Items ?? [];
    }

    private async Task<T?> GetSingleAsync<T>(string token, string path, CancellationToken ct)
    {
        using var request = NewRequest(HttpMethod.Get, path, token);
        using var response = await _httpClient.SendAsync(request, ct);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return default;
        }
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<T>>(JsonDefaults.Options, ct);
        return body is null ? default : body.Data;
    }

    private async Task<T?> PostAsync<T>(string token, string path, object requestBody, CancellationToken ct)
    {
        using var request = NewRequest(HttpMethod.Post, path, token);
        request.Content = JsonContent.Create(requestBody, options: JsonDefaults.Options);
        using var response = await _httpClient.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync(ct);
            throw new BackOfficeApiException((int)response.StatusCode, errorBody);
        }
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<T>>(JsonDefaults.Options, ct);
        return body is null ? default : body.Data;
    }

    private async Task<T?> PutAsync<T>(string token, string path, object requestBody, CancellationToken ct)
    {
        using var request = NewRequest(HttpMethod.Put, path, token);
        request.Content = JsonContent.Create(requestBody, options: JsonDefaults.Options);
        using var response = await _httpClient.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync(ct);
            throw new BackOfficeApiException((int)response.StatusCode, errorBody);
        }
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<T>>(JsonDefaults.Options, ct);
        return body is null ? default : body.Data;
    }

    private async Task DeleteAsync(string token, string path, CancellationToken ct)
    {
        using var request = NewRequest(HttpMethod.Delete, path, token);
        using var response = await _httpClient.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync(ct);
            throw new BackOfficeApiException((int)response.StatusCode, errorBody);
        }
    }

    private static HttpRequestMessage NewRequest(HttpMethod method, string path, string token)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        return request;
    }
}

public sealed class BackOfficeApiException : Exception
{
    public int StatusCode { get; }

    // The API's own messages from its problem details (ApiProblem), or the raw body when it isn't one.
    public string ApiMessage { get; }

    public BackOfficeApiException(int statusCode, string responseBody) : base(responseBody)
    {
        StatusCode = statusCode;
        ApiMessage = ReadMessage(responseBody);
    }

    private static string ReadMessage(string responseBody)
        => ApiProblem.Parse(responseBody)?.ToMessage() ?? responseBody;
}
