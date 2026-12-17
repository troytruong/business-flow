using System.Security.Claims;
using AngleSharp.Dom;
using Bunit;
using Bunit.TestDoubles;
using CmsBlazor.BackOffice.WebUI.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CmsBlazor.BackOffice.WebUI.Tests;

// A signed-in admin whose API calls go to a FakeCatalogueApi.
public abstract class CatalogueTestContext : TestContext
{
    protected FakeCatalogueApi Api { get; } = new();

    protected CatalogueTestContext()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;

        var authContext = this.AddTestAuthorization();
        authContext.SetAuthorized("Test Admin");
        authContext.SetClaims(new Claim(AdminClaimTypes.AccessToken, "fake-admin-token"));

        var httpClient = new HttpClient(Api) { BaseAddress = new Uri("http://backoffice-api.test") };
        Services.AddSingleton(new BackOfficeApiClient(httpClient));
        Services.AddScoped<CurrentAdminAccessor>();
    }

    // The input or select of the form field whose label reads exactly `label`.
    protected static IElement Field(IRenderedFragment cut, string label)
        => cut.FindAll(".form-field")
            .First(f => f.QuerySelector("label")?.TextContent.Trim() == label)
            .QuerySelector("input, select")!;

    protected static IElement Button(IRenderedFragment cut, string text)
        => cut.FindAll("button").First(b => b.TextContent.Trim() == text);
}
