using Bunit;
using CmsBlazor.BackOffice.WebUI.Components.Pages;
using Xunit;
using static CmsBlazor.BackOffice.WebUI.Tests.FakeCatalogueApi;

namespace CmsBlazor.BackOffice.WebUI.Tests;

// The Currencies, Unit Types, Product Types and Attributes pages, against FakeCatalogueApi.
public sealed class CataloguePagesTests : CatalogueTestContext
{
    [Fact]
    public async Task Currencies_marks_the_internal_one_which_cannot_be_deactivated_and_creating_posts_it()
    {
        var cut = RenderComponent<Currencies>();
        cut.WaitForState(() => cut.FindAll("tbody tr").Count == 2);
        Assert.Contains("Internal", cut.FindAll("tbody tr").Single(r => r.TextContent.Contains("CREDIT")).TextContent);

        await cut.InvokeAsync(() => cut.FindAll("tbody tr").Single(r => r.TextContent.Contains("CREDIT")).QuerySelector("button")!.Click());
        Assert.True(cut.Find("input[type=checkbox]").HasAttribute("disabled"));

        await cut.InvokeAsync(() => Button(cut, "+ New Currency").Click());
        await cut.InvokeAsync(() => Field(cut, "Code").Change("nzd"));
        await cut.InvokeAsync(() => Field(cut, "Name").Change("New Zealand Dollar"));
        await cut.InvokeAsync(() => Button(cut, "Create").Click());

        cut.WaitForState(() => cut.Markup.Contains("Currency NZD created."));
        var post = Assert.Single(Api.Requests, r => r.Method == HttpMethod.Post && r.Path == "/api/currencies/v1").Json;
        Assert.Equal("nzd", post.GetProperty("code").GetString());
        Assert.Equal(2, post.GetProperty("decimalPlaces").GetInt32());
        Assert.Equal(3, cut.FindAll("tbody tr").Count);
    }

    [Fact]
    public async Task Product_types_lock_their_unit_once_used_and_creating_one_posts_it_with_no_currency()
    {
        var cut = RenderComponent<ProductTypes>();
        cut.WaitForState(() => cut.FindAll("tbody tr").Count == 1);
        var row = cut.Find("tbody tr").TextContent;
        Assert.Contains("Each", row);
        // What its products are paid in is per price, not per type.
        Assert.DoesNotContain("CREDIT", row);

        await cut.InvokeAsync(() => Button(cut, "Edit").Click());
        // The type has products, so the unit its prices are per is locked.
        Assert.True(Field(cut, "Sold per").HasAttribute("disabled"));
        Assert.DoesNotContain(cut.FindAll(".form-field label"), l => l.TextContent.Trim() == "Paid in");
        Assert.Contains("The unit is locked", cut.Markup);

        await cut.InvokeAsync(() => Button(cut, "+ New Product Type").Click());
        await cut.InvokeAsync(() => Field(cut, "Code").Change("consult"));
        await cut.InvokeAsync(() => Field(cut, "Name").Change("Consultation"));
        await cut.InvokeAsync(() => Field(cut, "Sold per").Change(HourId.ToString()));
        await cut.InvokeAsync(() => Button(cut, "Create").Click());

        cut.WaitForState(() => cut.Markup.Contains("Product type CONSULT created."));
        var post = Assert.Single(Api.Requests, r => r.Method == HttpMethod.Post && r.Path == "/api/producttypes/v1").Json;
        Assert.Equal("consult", post.GetProperty("code").GetString());
        Assert.Equal(HourId, post.GetProperty("unitTypeId").GetGuid());
        Assert.False(post.TryGetProperty("currencyId", out _));
        Assert.Equal(2, cut.FindAll("tbody tr").Count);
    }

    [Fact]
    public async Task Unit_types_lists_them_and_creating_posts_code_and_name()
    {
        var cut = RenderComponent<UnitTypes>();
        cut.WaitForState(() => cut.FindAll("tbody tr").Count == 2);

        await cut.InvokeAsync(() => Button(cut, "+ New Unit Type").Click());
        await cut.InvokeAsync(() => Field(cut, "Code").Change("day"));
        await cut.InvokeAsync(() => Field(cut, "Name").Change("Day"));
        await cut.InvokeAsync(() => Button(cut, "Create").Click());

        cut.WaitForState(() => cut.Markup.Contains("Unit type DAY created."));
        var post = Assert.Single(Api.Requests, r => r.Method == HttpMethod.Post && r.Path == "/api/unittypes/v1").Json;
        Assert.Equal("day", post.GetProperty("code").GetString());
        Assert.Equal("Day", post.GetProperty("name").GetString());
        Assert.Equal(3, cut.FindAll("tbody tr").Count);
    }

    [Fact]
    public async Task Attributes_lists_them_and_creating_posts_code_and_name()
    {
        var cut = RenderComponent<Attributes>();
        cut.WaitForState(() => cut.FindAll("tbody tr").Count == 1);
        Assert.Contains("SIZE", cut.Find("tbody tr").TextContent);

        await cut.InvokeAsync(() => Button(cut, "+ New Attribute").Click());
        await cut.InvokeAsync(() => Field(cut, "Code").Change("colour"));
        await cut.InvokeAsync(() => Field(cut, "Name").Change("Colour"));
        await cut.InvokeAsync(() => Button(cut, "Create").Click());

        cut.WaitForState(() => cut.Markup.Contains("Attribute COLOUR created."));
        var post = Assert.Single(Api.Requests, r => r.Method == HttpMethod.Post && r.Path == "/api/attributes/v1").Json;
        Assert.Equal("colour", post.GetProperty("code").GetString());
        Assert.Equal("Colour", post.GetProperty("name").GetString());
        Assert.Equal(2, cut.FindAll("tbody tr").Count);
    }
}
