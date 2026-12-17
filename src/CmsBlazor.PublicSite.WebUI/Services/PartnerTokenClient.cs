using CmsBlazor.PublicSite.WebUI.Models;
using CmsBlazor.PublicSite.WebUI.Options;
using Microsoft.Extensions.Options;

namespace CmsBlazor.PublicSite.WebUI.Services;

// Acquires and caches this app's own partner access token from Identity.WebApi's
// POST /api/partner/token. Registered as a singleton so the cached token is shared across all
// requests -- there is only ever one partner identity for this whole app, never a per-user one.
public sealed class PartnerTokenClient
{
    private readonly HttpClient _httpClient;
    private readonly PartnerOptions _options;
    private readonly SemaphoreSlim _refreshLock = new(1, 1);

    private string? _cachedToken;
    private DateTime _cachedTokenExpiresAt = DateTime.MinValue;

    // This needs to be a true singleton so the cached token is actually shared -- but
    // AddHttpClient<TClient>() registers typed clients as transient (a fresh instance, and fresh
    // cache, per resolution). Taking IHttpClientFactory and creating the named client ourselves
    // lets the class itself be registered with AddSingleton instead.
    public PartnerTokenClient(IHttpClientFactory httpClientFactory, IOptions<PartnerOptions> options)
    {
        _httpClient = httpClientFactory.CreateClient(HttpClientNames.Identity);
        _options = options.Value;
    }

    public async Task<string> GetAccessTokenAsync(CancellationToken cancellationToken = default)
    {
        // 1-minute safety margin so a token doesn't expire mid-flight on the next call.
        if (_cachedToken is not null && DateTime.UtcNow < _cachedTokenExpiresAt.AddMinutes(-1))
        {
            return _cachedToken;
        }

        await _refreshLock.WaitAsync(cancellationToken);
        try
        {
            if (_cachedToken is not null && DateTime.UtcNow < _cachedTokenExpiresAt.AddMinutes(-1))
            {
                return _cachedToken;
            }

            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/partner/token")
            {
                Content = JsonContent.Create(new PartnerTokenRequestDto
                {
                    PartnerId = _options.PartnerId,
                    PartnerSignature = _options.PartnerSignature
                }, options: JsonDefaults.Options)
            };
            // Must be a single physical header line -- Kestrel rejects raw embedded newlines in a
            // header value (obsolete HTTP/1.1 line folding). Collapsing to spaces is exactly what
            // .NET's PEM parser tolerates on the receiving end (see partner-gen's PUBLIC_KEY_ONELINE).
            request.Headers.Add("X-Partner-Public-Key", _options.PublicKeyPem.Replace("\n", " "));

            using var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();

            var body = await response.Content.ReadFromJsonAsync<PartnerTokenResponseDto>(JsonDefaults.Options, cancellationToken)
                ?? throw new InvalidOperationException("Partner token response body was empty.");

            _cachedToken = body.AccessToken;
            _cachedTokenExpiresAt = body.ExpiresAt;
            return _cachedToken;
        }
        finally
        {
            _refreshLock.Release();
        }
    }
}
