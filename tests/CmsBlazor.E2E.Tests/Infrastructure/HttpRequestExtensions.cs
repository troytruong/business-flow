using System.Net.Http.Headers;

namespace CmsBlazor.E2E.Tests.Infrastructure;

internal static class HttpRequestExtensions
{
    public static HttpRequestMessage NewAuthorizedRequest(HttpMethod method, string path, string bearerToken)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
        return request;
    }
}
