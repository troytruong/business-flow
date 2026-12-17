using System.Text.Json;

namespace CmsBlazor.E2E.Tests.Infrastructure;

// Mirrors the same gotcha documented in every UI client in this repo: the APIs serialize with
// ASP.NET Core's default camelCase, so this must be passed explicitly to every
// ReadFromJsonAsync/JsonContent.Create call or PascalCase-vs-camelCase silently fails to bind.
internal static class JsonDefaults
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);
}
