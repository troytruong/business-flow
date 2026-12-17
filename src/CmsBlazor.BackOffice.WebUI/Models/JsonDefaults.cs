using System.Text.Json;

namespace CmsBlazor.BackOffice.WebUI.Models;

// CmsBlazor's APIs serialize with ASP.NET Core's default MVC JSON options (camelCase), but every
// DTO here is written PascalCase to match the C# source it mirrors. HttpContent.ReadFromJsonAsync
// / JsonContent.Create default to case-SENSITIVE matching when no options are passed, which would
// silently fail to bind "partnerId" -> PartnerId -- every call in this project must pass this
// explicitly.
public static class JsonDefaults
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);
}
