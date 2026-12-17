using Bunit;
using CmsBlazor.BackOffice.WebUI.Components.Pages;
using Xunit;
using static CmsBlazor.BackOffice.WebUI.Tests.FakeCatalogueApi;

namespace CmsBlazor.BackOffice.WebUI.Tests;

// Drives Products.razor's render tree and handlers against FakeCatalogueApi, so what the page SENDS
// (and what it shows afterwards) is checked without a browser.
public sealed class ProductsTests : CatalogueTestContext
{
    [Fact]
    public void Lists_each_product_with_its_default_variants_price_in_its_currency_and_unit()
    {
        var cut = RenderComponent<Products>();

        cut.WaitForState(() => cut.FindAll("tbody tr").Count == 1);
        var row = cut.Find("tbody tr").TextContent;
        Assert.Contains("ESTIMATION", row);
        // The internal currency by its symbol.
        Assert.Contains("10 CR per Each", row);
        Assert.Contains("Active", row);
    }

    [Fact]
    public async Task Setting_a_variant_price_posts_the_currency_and_amount_and_shows_it_as_current()
    {
        var cut = RenderComponent<Products>();
        cut.WaitForState(() => cut.FindAll("tbody tr").Count == 1);

        await cut.InvokeAsync(() => Button(cut, "Manage").Click());
        cut.WaitForState(() => cut.Markup.Contains("Variants"));
        await cut.InvokeAsync(() => Button(cut, "Prices").Click());
        cut.WaitForState(() => cut.Markup.Contains("Prices of Standard"));

        await cut.InvokeAsync(() => cut.Find("input[type=number]").Change("12"));
        await cut.InvokeAsync(() => Button(cut, "Set price").Click());
        cut.WaitForState(() => cut.Markup.Contains("Price set."));

        var post = Assert.Single(Api.Requests, r => r.Method == HttpMethod.Post
            && r.Path == $"/api/products/v1/{EstimationId}/variants/{StandardId}/prices");
        Assert.Equal(12m, post.Json.GetProperty("amount").GetDecimal());
        // The currency it already sells in, preselected.
        Assert.Equal(CreditCurrencyId, post.Json.GetProperty("currencyId").GetGuid());

        // The variant row, the list and the history all show the new price.
        Assert.Contains("12 CR per Each", cut.Markup);
        Assert.Equal(2, Api.PriceHistory.Count);
        Assert.Contains("Current", cut.Markup);
    }

    [Fact]
    public async Task Creating_a_product_sends_its_type_attributes_and_a_first_variant_with_values_and_a_price()
    {
        var cut = RenderComponent<Products>();
        cut.WaitForState(() => cut.FindAll("tbody tr").Count == 1);

        await cut.InvokeAsync(() => Button(cut, "+ New Product").Click());
        await cut.InvokeAsync(() => Field(cut, "Code").Change("report"));
        await cut.InvokeAsync(() => Field(cut, "Name").Change("Report"));
        await cut.InvokeAsync(() => Field(cut, "Type").Change(EstimationTypeId.ToString()));
        // Choosing the type shows what the price is per: its unit. The currency is the price's own.
        cut.WaitForState(() => cut.Markup.Contains("per Each -- more currencies"));
        await cut.InvokeAsync(() => cut.FindAll("label").First(l => l.TextContent.Trim() == "Size").QuerySelector("input")!.Change(true));
        // Selecting an attribute asks the first variant for its value.
        cut.WaitForState(() => cut.FindAll(".form-field").Any(f => f.QuerySelector("label")?.TextContent.Trim() == "Size"));
        await cut.InvokeAsync(() => Field(cut, "Size").Change("Large"));
        await cut.InvokeAsync(() => Field(cut, "Price").Change("7.5"));
        await cut.InvokeAsync(() => PriceField(cut).QuerySelector("select")!.Change(AudId.ToString()));
        await cut.InvokeAsync(() => Button(cut, "Create").Click());

        cut.WaitForState(() => cut.Markup.Contains("created."));
        var post = Assert.Single(Api.Requests, r => r.Method == HttpMethod.Post && r.Path == "/api/products/v1").Json;
        Assert.Equal("report", post.GetProperty("code").GetString());
        Assert.Equal(EstimationTypeId, post.GetProperty("productTypeId").GetGuid());
        Assert.Equal(SizeId, Assert.Single(post.GetProperty("attributeIds").EnumerateArray()).GetGuid());
        var variant = post.GetProperty("variant");
        Assert.Equal("STANDARD", variant.GetProperty("code").GetString());
        var value = Assert.Single(variant.GetProperty("values").EnumerateArray());
        Assert.Equal(SizeId, value.GetProperty("attributeId").GetGuid());
        Assert.Equal("Large", value.GetProperty("value").GetString());
        var price = Assert.Single(variant.GetProperty("prices").EnumerateArray());
        Assert.Equal(AudId, price.GetProperty("currencyId").GetGuid());
        Assert.Equal(7.5m, price.GetProperty("amount").GetDecimal());
    }

    [Fact]
    public async Task A_variant_is_priced_separately_per_currency_and_can_stop_selling_in_one()
    {
        var cut = RenderComponent<Products>();
        cut.WaitForState(() => cut.FindAll("tbody tr").Count == 1);
        await cut.InvokeAsync(() => Button(cut, "Manage").Click());
        cut.WaitForState(() => cut.Markup.Contains("Variants"));
        await cut.InvokeAsync(() => Button(cut, "Prices").Click());
        cut.WaitForState(() => cut.Markup.Contains("Prices of Standard"));

        // A second currency, with its own price -- the CREDIT one is left alone.
        await cut.InvokeAsync(() => cut.Find("input[type=number]").Change("3.5"));
        await cut.InvokeAsync(() => cut.FindAll("select").Last(s => s.QuerySelectorAll("option").Any(o => o.TextContent.Trim() == "AUD")).Change(AudId.ToString()));
        await cut.InvokeAsync(() => Button(cut, "Set price").Click());
        cut.WaitForState(() => cut.Markup.Contains("Price set."));
        var post = Assert.Single(Api.Requests, r => r.Method == HttpMethod.Post && r.Path.EndsWith("/prices")).Json;
        Assert.Equal(AudId, post.GetProperty("currencyId").GetGuid());
        // Both current prices, by currency code.
        Assert.Contains("3.50 AUD / 10 CR per Each", cut.Markup);

        await cut.InvokeAsync(() => Button(cut, "Stop selling in CREDIT").Click());
        cut.WaitForState(() => cut.Markup.Contains("No longer sold in CREDIT."));
        Assert.Single(Api.Requests, r => r.Method == HttpMethod.Delete
            && r.Path == $"/api/products/v1/{EstimationId}/variants/{StandardId}/prices/{CreditCurrencyId}");
        Assert.DoesNotContain(cut.FindAll("button"), b => b.TextContent.Trim() == "Stop selling in CREDIT");
        Assert.Contains("Stop selling in AUD", cut.Markup);
    }

    private static AngleSharp.Dom.IElement PriceField(IRenderedFragment cut)
        => cut.FindAll(".form-field").First(f => f.QuerySelector("label")?.TextContent.Trim() == "Price");

    [Fact]
    public async Task Adding_a_variant_posts_it_to_the_products_variants()
    {
        var cut = RenderComponent<Products>();
        cut.WaitForState(() => cut.FindAll("tbody tr").Count == 1);

        await cut.InvokeAsync(() => Button(cut, "Manage").Click());
        await cut.InvokeAsync(() => Button(cut, "+ Add variant").Click());
        await cut.InvokeAsync(() => Field(cut, "Code").Change("premium"));
        await cut.InvokeAsync(() => cut.FindAll(".card .card .form-field").First(f => f.QuerySelector("label")?.TextContent.Trim() == "Name").QuerySelector("input")!.Change("Premium"));
        await cut.InvokeAsync(() => Button(cut, "Create variant").Click());

        cut.WaitForState(() => cut.Markup.Contains("Variant created."));
        var post = Assert.Single(Api.Requests, r => r.Method == HttpMethod.Post && r.Path == $"/api/products/v1/{EstimationId}/variants").Json;
        Assert.Equal("premium", post.GetProperty("code").GetString());
        Assert.Equal("Premium", post.GetProperty("name").GetString());
        Assert.Contains("PREMIUM", cut.Markup);
    }
}
