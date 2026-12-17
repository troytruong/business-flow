using System.Net.Http.Json;

namespace CmsBlazor.E2E.Tests.Infrastructure;

// Mirrors CmsBlazor.Core.Abstracts.BaseResponse<T>/BasePaginatedResponse<T,T>'s JSON shape on
// success. Every error is an ApiProblem instead (below).
// Identity.WebApi's own controllers (BackOfficeAuth/PublicSiteAuth/PartnerAuth) do NOT use this
// envelope -- they return bare token DTOs directly, see AuthTokenResponse/PartnerTokenResponse.
internal sealed class ApiResponse<T>
{
    public T? Data { get; set; }
    public string? ErrorCode { get; set; }
    public bool Success { get; set; }
    public string? Message { get; set; }
}

internal sealed class PaginatedApiResponse<T>
{
    public PaginatedData<T>? Data { get; set; }
    public string? ErrorCode { get; set; }
    public bool Success { get; set; }
    public string? Message { get; set; }
}

// Every list endpoint answers a page: Items, TotalCount (the whole list) and TotalFilteredCount (what
// the criteria matched). The page size is at least 25 -- a test looking for its own row among
// everything other tests created asks for pageSize=500.
internal sealed class PaginatedData<T>
{
    public List<T> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int TotalFilteredCount { get; set; }

    public static async Task<PaginatedData<T>> ReadAsync(HttpResponseMessage response)
        => (await response.Content.ReadFromJsonAsync<PaginatedApiResponse<T>>(JsonDefaults.Options))?.Data
            ?? throw new InvalidOperationException($"Response had no page. Status={response.StatusCode}");
}

internal sealed class AuthTokenResponse
{
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }

    // Set when an admin (ResetConsumerPasswordCommandHandler) has just set a temporary password
    // for this consumer -- see ConsumersControllerTests' admin reset-password round trip.
    public bool MustChangePassword { get; set; }
}

internal sealed class PartnerTokenResponse
{
    public string AccessToken { get; set; } = string.Empty;
    public string TokenType { get; set; } = string.Empty;
    public string Scope { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
}

// Minimal shape for entities created only as a prerequisite for the controller actually under
// test (e.g. a NDISSupportCategory/NDISRegistrationGroup created just so a NDISSupportItem test has somewhere
// to attach) -- nothing but the Id is ever asserted on in that case.
internal sealed class IdDto
{
    public Guid Id { get; set; }
}

// Mirrors PublicSiteAuthController.VerifyRegistrationOtp's { VerificationToken } response body --
// see E2EFixture.RegisterConsumerViaEmailVerificationAsync and ConsumerRegistrationVerificationService.
internal sealed class VerifyRegistrationOtpResultDto
{
    public string VerificationToken { get; set; } = string.Empty;
}

// Every error BackOffice.WebApi and PublicSite.WebApi answer: a standard ValidationProblemDetails.
// Errors is keyed by request field when the request's annotations rejected it, otherwise by the
// error code ("NotFound", "ValidationFailed") or, for a bare 401/403, "Unauthorized"/"Forbidden".
internal sealed class ApiProblem
{
    public string? Type { get; set; }
    public string? Title { get; set; }
    public int? Status { get; set; }
    public Dictionary<string, string[]> Errors { get; set; } = [];
    public string? TraceId { get; set; }

    // Every message, in one string -- for asserting on what a person would read.
    public string Messages => string.Join(" ", Errors.Values.SelectMany(messages => messages));

    public static async Task<ApiProblem> ReadAsync(HttpResponseMessage response)
        => await response.Content.ReadFromJsonAsync<ApiProblem>(JsonDefaults.Options)
            ?? throw new InvalidOperationException($"Response had no problem details. Status={response.StatusCode}");
}
