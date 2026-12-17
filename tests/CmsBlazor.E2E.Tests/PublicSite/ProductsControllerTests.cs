using System.Net;
using System.Net.Http.Json;
using CmsBlazor.E2E.Tests.Infrastructure;
using Xunit;
using static CmsBlazor.E2E.Tests.Infrastructure.HttpRequestExtensions;

namespace CmsBlazor.E2E.Tests.PublicSite;

// What things cost, as a consumer sees them. The estimation price's "not available" 404 is covered
// in EstimationControllerTests, next to the facts that deactivate the product.
[Collection("E2E")]
public sealed class ProductsControllerTests
{
    private readonly E2EFixture _fx;

    public ProductsControllerTests(E2EFixture fixture)
    {
        _fx = fixture;
    }

    [Fact]
    public async Task Estimation_price_is_the_default_variants_current_price_per_each_in_credits()
    {
        using var response = await _fx.PublicSiteApi.SendAsync(NewAuthorizedRequest(HttpMethod.Get, "/api/products/v1/estimation", _fx.ConsumerAccessToken));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var price = (await response.Content.ReadFromJsonAsync<ApiResponse<EstimationPriceDto>>(JsonDefaults.Options))!.Data!;
        Assert.NotEqual(Guid.Empty, price.ProductId);
        Assert.NotEqual(Guid.Empty, price.VariantId);
        Assert.False(string.IsNullOrWhiteSpace(price.Name));
        Assert.True(price.Amount > 0m);
        Assert.Equal("CREDIT", price.CurrencyCode);
        Assert.Equal("EACH", price.UnitTypeCode);

        // Consumers only.
        using var anonymousResponse = await _fx.PublicSiteApi.GetAsync("/api/products/v1/estimation");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousResponse.StatusCode);
    }

    [Fact]
    public async Task Credit_offer_lists_the_credit_variants_on_sale_priced_per_point_in_each_currency_default_first()
    {
        using var response = await _fx.PublicSiteApi.SendAsync(NewAuthorizedRequest(HttpMethod.Get, "/api/products/v1/credit", _fx.ConsumerAccessToken));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var offer = (await response.Content.ReadFromJsonAsync<ApiResponse<CreditOfferDto>>(JsonDefaults.Options))!.Data!;
        Assert.Equal("POINT", offer.UnitTypeCode);
        Assert.NotEmpty(offer.Variants);
        Assert.True(offer.Variants[0].IsDefault);
        // Each variant with a price per currency it's sold in -- real currencies only, never credits.
        Assert.Contains(offer.Variants[0].Prices, p => p.CurrencyCode == "AUD" && p.UnitPrice > 0m);
        Assert.All(offer.Variants, v => Assert.All(v.Prices, p => Assert.NotEqual("CREDIT", p.CurrencyCode)));

        using var anonymousResponse = await _fx.PublicSiteApi.GetAsync("/api/products/v1/credit");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousResponse.StatusCode);
    }
}

internal sealed class EstimationPriceDto
{
    public Guid ProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public Guid VariantId { get; set; }
    public decimal Amount { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public string UnitTypeCode { get; set; } = string.Empty;
}

internal sealed class CreditOfferDto
{
    public Guid ProductId { get; set; }
    public string UnitTypeCode { get; set; } = string.Empty;
    public List<CreditOfferVariantDto> Variants { get; set; } = [];
}

internal sealed class CreditOfferVariantDto
{
    public Guid VariantId { get; set; }
    public string Code { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
    public List<CreditOfferPriceDto> Prices { get; set; } = [];
}

internal sealed class CreditOfferPriceDto
{
    public string CurrencyCode { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
}
