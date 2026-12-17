using CmsBlazor.BackOffice.WebUI.Models;

namespace CmsBlazor.BackOffice.WebUI.Services;

public sealed record AuthResult(bool Success, AuthTokenDto? Token, string? Error);

// Calls Identity.WebApi's backoffice.auth.login action on behalf of the browser user, fronted by
// this app's own partner identity (see PartnerTokenClient) -- CmsPartnerAuthorizeAttribute gates
// login and an admin's browser can never hold the partner credential itself. There is no
// register action for BackOffice by design -- admin accounts are provisioned via UsersController
// (or the one-time bootstrap script for the very first admin).
public sealed class AdminAuthApiClient
{
    private readonly HttpClient _httpClient;
    private readonly PartnerTokenClient _partnerTokenClient;

    public AdminAuthApiClient(HttpClient httpClient, PartnerTokenClient partnerTokenClient)
    {
        _httpClient = httpClient;
        _partnerTokenClient = partnerTokenClient;
    }

    public async Task<AuthResult> LoginAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        var partnerToken = await _partnerTokenClient.GetAccessTokenAsync(cancellationToken);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/backoffice/auth/login")
        {
            Content = JsonContent.Create(new LoginRequestDto { Email = email, Password = password }, options: JsonDefaults.Options)
        };
        request.Headers.Add("X-Partner-Token", partnerToken);
        request.Headers.Add("X-Scope", "backoffice.auth.login");

        using var response = await _httpClient.SendAsync(request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
            return new AuthResult(false, null, string.IsNullOrWhiteSpace(errorBody)
                ? $"Request failed with status {(int)response.StatusCode}."
                : errorBody);
        }

        var token = await response.Content.ReadFromJsonAsync<AuthTokenDto>(JsonDefaults.Options, cancellationToken);
        return token is null
            ? new AuthResult(false, null, "Login response body was empty.")
            : new AuthResult(true, token, null);
    }
}
