using System.Net;
using System.Net.Http.Json;
using CmsBlazor.E2E.Tests.Infrastructure;
using Xunit;
using static CmsBlazor.E2E.Tests.Infrastructure.HttpRequestExtensions;

namespace CmsBlazor.E2E.Tests.BackOffice;

// Products, their attributes, their variants and each variant's prices -- one per currency it's sold
// in, each set on its own (nothing converts), per the type's one unit. The round trip
// works on a product type and product it creates itself; the seeded ESTIMATION and CREDIT products
// are only read there, since every estimation and every fixture top-up in the suite goes through them.
[Collection("E2E")]
public sealed class ProductsControllerTests
{
    private readonly E2EFixture _fx;

    public ProductsControllerTests(E2EFixture fixture)
    {
        _fx = fixture;
    }

    [Fact]
    public async Task Product_round_trip_covers_attributes_variants_and_prices_per_currency()
    {
        // The seeded products: Estimation sold per Each in credits, Credit per Point in AUD.
        using var listResponse = await SendAsync(HttpMethod.Get, "/api/products/v1?pageSize=500");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var seeded = (await PaginatedData<CatalogueProductDto>.ReadAsync(listResponse)).Items;
        var estimation = Assert.Single(seeded, p => p.Code == "ESTIMATION");
        Assert.Equal("EACH", estimation.UnitTypeCode);
        Assert.True(Assert.Single(estimation.Variants, v => v.IsDefault).PriceIn("CREDIT") > 0m);
        var credit = Assert.Single(seeded, p => p.Code == "CREDIT");
        Assert.Equal("POINT", credit.UnitTypeCode);
        var creditDefault = Assert.Single(credit.Variants, v => v.IsDefault);
        Assert.True(creditDefault.PriceIn("AUD") > 0m);

        using var currenciesResponse = await SendAsync(HttpMethod.Get, "/api/currencies/v1?pageSize=500");
        var currencies = (await PaginatedData<CatalogueCurrencyDto>.ReadAsync(currenciesResponse)).Items;
        var aud = Assert.Single(currencies, c => c.Code == "AUD");
        var usd = Assert.Single(currencies, c => c.Code == "USD");
        var credits = Assert.Single(currencies, c => c.IsInternal);

        // Credits can't buy credits: the Credit product is never priced in the internal currency.
        using var creditsForCreditsResponse = await SendAsync(HttpMethod.Post,
            $"/api/products/v1/{credit.Id}/variants/{creditDefault.Id}/prices", Price(credits.Id, 1m));
        Assert.Equal(HttpStatusCode.BadRequest, creditsForCreditsResponse.StatusCode);

        // A type of our own (per Each), and two attributes.
        var type = await CreateProductTypeAsync();
        var size = await CreateAttributeAsync("size");
        var colour = await CreateAttributeAsync("colour");

        // Created with its type, its attributes, and a first variant -- the default -- with a value per
        // attribute and a price in each of two currencies.
        var code = $"e2e-{Guid.NewGuid():N}"[..20];
        using var createResponse = await SendAsync(HttpMethod.Post, "/api/products/v1", NewProduct(code, type.Id, [size.Id],
            new { code = "small", name = "Small", values = new[] { Value(size.Id, "S") }, prices = new[] { Price(aud.Id, 5.00m), Price(usd.Id, 3.50m) } }));
        Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
        var product = await ReadDataAsync<CatalogueProductDto>(createResponse);
        Assert.Equal(code.ToUpperInvariant(), product.Code);
        Assert.Equal(type.UnitTypeCode, product.UnitTypeCode);
        Assert.Equal(size.Id, Assert.Single(product.Attributes).AttributeId);
        var small = Assert.Single(product.Variants);
        Assert.Equal("SMALL", small.Code);
        Assert.True(small.IsDefault);
        Assert.Equal("S", Assert.Single(small.Values).Value);
        Assert.Equal(5.00m, small.PriceIn("AUD"));
        Assert.Equal(3.50m, small.PriceIn("USD"));

        using var duplicateResponse = await SendAsync(HttpMethod.Post, "/api/products/v1", NewProduct(code, type.Id, [],
            new { code = "a", name = "A", values = Array.Empty<object>(), prices = new[] { Price(aud.Id, 1m) } }));
        Assert.Equal(HttpStatusCode.BadRequest, duplicateResponse.StatusCode);
        using var unpricedResponse = await SendAsync(HttpMethod.Post, "/api/products/v1", NewProduct(code + "a", type.Id, [],
            new { code = "a", name = "A", values = Array.Empty<object>() }));
        Assert.Equal(HttpStatusCode.BadRequest, unpricedResponse.StatusCode);
        using var missingValueResponse = await SendAsync(HttpMethod.Post, "/api/products/v1", NewProduct(code + "b", type.Id, [size.Id],
            new { code = "a", name = "A", values = Array.Empty<object>(), prices = new[] { Price(aud.Id, 1m) } }));
        Assert.Equal(HttpStatusCode.BadRequest, missingValueResponse.StatusCode);
        // Finer than that currency allows.
        using var tooFineResponse = await SendAsync(HttpMethod.Post, "/api/products/v1", NewProduct(code + "c", type.Id, [],
            new { code = "a", name = "A", values = Array.Empty<object>(), prices = new[] { Price(aud.Id, 1.005m) } }));
        Assert.Equal(HttpStatusCode.BadRequest, tooFineResponse.StatusCode);
        // One price per currency, in a currency that exists.
        using var twiceResponse = await SendAsync(HttpMethod.Post, "/api/products/v1", NewProduct(code + "d", type.Id, [],
            new { code = "a", name = "A", values = Array.Empty<object>(), prices = new[] { Price(aud.Id, 1m), Price(aud.Id, 2m) } }));
        Assert.Equal(HttpStatusCode.BadRequest, twiceResponse.StatusCode);
        using var unknownCurrencyResponse = await SendAsync(HttpMethod.Post, "/api/products/v1", NewProduct(code + "e", type.Id, [],
            new { code = "a", name = "A", values = Array.Empty<object>(), prices = new[] { Price(Guid.NewGuid(), 1m) } }));
        Assert.Equal(HttpStatusCode.BadRequest, unknownCurrencyResponse.StatusCode);

        using var getResponse = await SendAsync(HttpMethod.Get, $"/api/products/v1/{product.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        Assert.Equal(product.Code, (await ReadDataAsync<CatalogueProductDto>(getResponse)).Code);

        using var updateResponse = await SendAsync(HttpMethod.Put, $"/api/products/v1/{product.Id}", new
        {
            name = "E2E Product Renamed", description = "Updated.", isActive = false
        });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await ReadDataAsync<CatalogueProductDto>(updateResponse);
        Assert.Equal("E2E Product Renamed", updated.Name);
        Assert.False(updated.IsActive);
        // Updating never touches variants or prices.
        Assert.Equal(5.00m, Assert.Single(updated.Variants).PriceIn("AUD"));

        // A second variant of a product WITH attributes must differ in its values, have a value for
        // every attribute and only for the product's own, and a code of its own. Prices are optional
        // for a later variant.
        using var largeResponse = await SendAsync(HttpMethod.Post, $"/api/products/v1/{product.Id}/variants", new
        {
            code = "large", name = "Large", values = new[] { Value(size.Id, "L") }, prices = new[] { Price(aud.Id, 20.00m) }
        });
        Assert.Equal(HttpStatusCode.OK, largeResponse.StatusCode);
        product = await ReadDataAsync<CatalogueProductDto>(largeResponse);
        var large = Assert.Single(product.Variants, v => v.Code == "LARGE");
        Assert.False(large.IsDefault);
        Assert.True(Assert.Single(product.Variants, v => v.Code == "SMALL").IsDefault);

        using var sameValuesResponse = await SendAsync(HttpMethod.Post, $"/api/products/v1/{product.Id}/variants", new
        {
            code = "other", name = "Other", values = new[] { Value(size.Id, " s ") }
        });
        Assert.Equal(HttpStatusCode.BadRequest, sameValuesResponse.StatusCode);
        using var sameCodeResponse = await SendAsync(HttpMethod.Post, $"/api/products/v1/{product.Id}/variants", new
        {
            code = "LARGE", name = "Large again", values = new[] { Value(size.Id, "XL") }
        });
        Assert.Equal(HttpStatusCode.BadRequest, sameCodeResponse.StatusCode);
        using var foreignAttributeResponse = await SendAsync(HttpMethod.Post, $"/api/products/v1/{product.Id}/variants", new
        {
            code = "red", name = "Red", values = new[] { Value(size.Id, "M"), Value(colour.Id, "Red") }
        });
        Assert.Equal(HttpStatusCode.BadRequest, foreignAttributeResponse.StatusCode);
        using var noValueResponse = await SendAsync(HttpMethod.Post, $"/api/products/v1/{product.Id}/variants", new
        {
            code = "none", name = "None", values = Array.Empty<object>()
        });
        Assert.Equal(HttpStatusCode.BadRequest, noValueResponse.StatusCode);

        using var variantsResponse = await SendAsync(HttpMethod.Get, $"/api/products/v1/{product.Id}/variants?pageSize=500");
        Assert.Equal(HttpStatusCode.OK, variantsResponse.StatusCode);
        var variants = await PaginatedData<CatalogueVariantDto>.ReadAsync(variantsResponse);
        Assert.Equal(2, variants.Items.Count);
        Assert.Equal(2, variants.TotalCount);
        using var searchVariantsResponse = await SendAsync(HttpMethod.Get, $"/api/products/v1/{product.Id}/variants?searchTerm={small.Code}");
        Assert.Equal(small.Id, Assert.Single((await PaginatedData<CatalogueVariantDto>.ReadAsync(searchVariantsResponse)).Items).Id);

        // Repricing one variant in one currency leaves its other currencies, and the other variant, alone.
        using var repriceResponse = await SendAsync(HttpMethod.Post, $"/api/products/v1/{product.Id}/variants/{small.Id}/prices", Price(aud.Id, 6.00m));
        Assert.Equal(HttpStatusCode.OK, repriceResponse.StatusCode);
        product = await ReadDataAsync<CatalogueProductDto>(repriceResponse);
        small = Assert.Single(product.Variants, v => v.Id == small.Id);
        large = Assert.Single(product.Variants, v => v.Id == large.Id);
        Assert.Equal(6.00m, small.PriceIn("AUD"));
        Assert.Equal(3.50m, small.PriceIn("USD"));
        Assert.Equal(20.00m, large.PriceIn("AUD"));
        Assert.Null(large.PriceIn("USD"));

        using var zeroPriceResponse = await SendAsync(HttpMethod.Post, $"/api/products/v1/{product.Id}/variants/{small.Id}/prices", Price(aud.Id, 0m));
        Assert.Equal(HttpStatusCode.BadRequest, zeroPriceResponse.StatusCode);

        // A price is never edited in place: the old one is closed, the new one current -- per currency.
        using var pricesResponse = await SendAsync(HttpMethod.Get, $"/api/products/v1/{product.Id}/variants/{small.Id}/prices?pageSize=500");
        Assert.Equal(HttpStatusCode.OK, pricesResponse.StatusCode);
        var prices = (await PaginatedData<CatalogueVariantPriceDto>.ReadAsync(pricesResponse)).Items;
        Assert.Equal(3, prices.Count);
        // Newest first: the reprice is the newest row.
        Assert.Equal(("AUD", 6.00m, true), (prices[0].CurrencyCode, prices[0].Amount, prices[0].IsCurrent));
        Assert.Null(prices[0].EffectiveTo);

        // One currency's own history, by its filter.
        using var audPricesResponse = await SendAsync(HttpMethod.Get, $"/api/products/v1/{product.Id}/variants/{small.Id}/prices?currencyId={aud.Id}");
        var audPrices = await PaginatedData<CatalogueVariantPriceDto>.ReadAsync(audPricesResponse);
        Assert.Equal((3, 2), (audPrices.TotalCount, audPrices.TotalFilteredCount));
        Assert.Equal([(6.00m, true), (5.00m, false)], audPrices.Items.Select(p => (p.Amount, p.IsCurrent)));
        Assert.NotNull(audPrices.Items[1].EffectiveTo);
        using var usdPricesResponse = await SendAsync(HttpMethod.Get, $"/api/products/v1/{product.Id}/variants/{small.Id}/prices?currencyId={usd.Id}");
        var usdPrice = Assert.Single((await PaginatedData<CatalogueVariantPriceDto>.ReadAsync(usdPricesResponse)).Items);
        Assert.Equal(("USD", 3.50m, true), (usdPrice.CurrencyCode, usdPrice.Amount, usdPrice.IsCurrent));

        // Stop selling it in USD: that price closes, with nothing new; AUD carries on.
        using var stopUsdResponse = await SendAsync(HttpMethod.Delete, $"/api/products/v1/{product.Id}/variants/{small.Id}/prices/{usd.Id}");
        Assert.Equal(HttpStatusCode.OK, stopUsdResponse.StatusCode);
        small = Assert.Single((await ReadDataAsync<CatalogueProductDto>(stopUsdResponse)).Variants, v => v.Id == small.Id);
        Assert.Equal("AUD", Assert.Single(small.CurrentPrices).CurrencyCode);
        using var stopAgainResponse = await SendAsync(HttpMethod.Delete, $"/api/products/v1/{product.Id}/variants/{small.Id}/prices/{usd.Id}");
        Assert.Equal(HttpStatusCode.NotFound, stopAgainResponse.StatusCode);
        using var afterStopResponse = await SendAsync(HttpMethod.Get, $"/api/products/v1/{product.Id}/variants/{small.Id}/prices?pageSize=500");
        Assert.False(Assert.Single((await PaginatedData<CatalogueVariantPriceDto>.ReadAsync(afterStopResponse)).Items, p => p.CurrencyCode == "USD").IsCurrent);

        // Exactly one default: making Large the default moves the flag; it can't simply be unset.
        using var defaultResponse = await SendAsync(HttpMethod.Put, $"/api/products/v1/{product.Id}/variants/{large.Id}", new
        {
            name = "Large", isActive = true, isDefault = true, values = Array.Empty<object>()
        });
        Assert.Equal(HttpStatusCode.OK, defaultResponse.StatusCode);
        product = await ReadDataAsync<CatalogueProductDto>(defaultResponse);
        Assert.Equal(large.Id, Assert.Single(product.Variants, v => v.IsDefault).Id);
        using var unsetDefaultResponse = await SendAsync(HttpMethod.Put, $"/api/products/v1/{product.Id}/variants/{large.Id}", new
        {
            name = "Large", isActive = true, isDefault = false, values = Array.Empty<object>()
        });
        Assert.Equal(HttpStatusCode.BadRequest, unsetDefaultResponse.StatusCode);
        // Nor can an edit make two variants identical.
        using var collideResponse = await SendAsync(HttpMethod.Put, $"/api/products/v1/{product.Id}/variants/{small.Id}", new
        {
            name = "Small", isActive = true, isDefault = false, values = new[] { Value(size.Id, "l") }
        });
        Assert.Equal(HttpStatusCode.BadRequest, collideResponse.StatusCode);

        // An attribute added later is empty on existing variants...
        using var assignResponse = await SendAsync(HttpMethod.Post, $"/api/products/v1/{product.Id}/attributes", new { attributeId = colour.Id });
        Assert.Equal(HttpStatusCode.OK, assignResponse.StatusCode);
        product = await ReadDataAsync<CatalogueProductDto>(assignResponse);
        Assert.Equal(2, product.Attributes.Count);
        Assert.All(product.Variants, v => Assert.DoesNotContain(v.Values, x => x.AttributeId == colour.Id));
        using var assignAgainResponse = await SendAsync(HttpMethod.Post, $"/api/products/v1/{product.Id}/attributes", new { attributeId = colour.Id });
        Assert.Equal(HttpStatusCode.BadRequest, assignAgainResponse.StatusCode);

        // ...and one can only be removed while no variant has a value for it.
        using var removeUsedResponse = await SendAsync(HttpMethod.Delete, $"/api/products/v1/{product.Id}/attributes/{size.Id}");
        Assert.Equal(HttpStatusCode.BadRequest, removeUsedResponse.StatusCode);
        using var removeUnusedResponse = await SendAsync(HttpMethod.Delete, $"/api/products/v1/{product.Id}/attributes/{colour.Id}");
        Assert.Equal(HttpStatusCode.OK, removeUnusedResponse.StatusCode);
        Assert.Equal(size.Id, Assert.Single((await ReadDataAsync<CatalogueProductDto>(removeUnusedResponse)).Attributes).AttributeId);

        var unknown = Guid.NewGuid();
        using var unknownGet = await SendAsync(HttpMethod.Get, $"/api/products/v1/{unknown}");
        Assert.Equal(HttpStatusCode.NotFound, unknownGet.StatusCode);
        using var unknownUpdate = await SendAsync(HttpMethod.Put, $"/api/products/v1/{unknown}", new { name = "x", isActive = true });
        Assert.Equal(HttpStatusCode.NotFound, unknownUpdate.StatusCode);
        using var unknownVariants = await SendAsync(HttpMethod.Get, $"/api/products/v1/{unknown}/variants?pageSize=500");
        Assert.Equal(HttpStatusCode.NotFound, unknownVariants.StatusCode);
        using var unknownVariantUpdate = await SendAsync(HttpMethod.Put, $"/api/products/v1/{product.Id}/variants/{unknown}", new { name = "x", isActive = true });
        Assert.Equal(HttpStatusCode.NotFound, unknownVariantUpdate.StatusCode);
        using var unknownPrices = await SendAsync(HttpMethod.Get, $"/api/products/v1/{product.Id}/variants/{unknown}/prices?pageSize=500");
        Assert.Equal(HttpStatusCode.NotFound, unknownPrices.StatusCode);
        using var unknownReprice = await SendAsync(HttpMethod.Post, $"/api/products/v1/{product.Id}/variants/{unknown}/prices", Price(aud.Id, 1m));
        Assert.Equal(HttpStatusCode.NotFound, unknownReprice.StatusCode);
        using var unknownStop = await SendAsync(HttpMethod.Delete, $"/api/products/v1/{product.Id}/variants/{unknown}/prices/{aud.Id}");
        Assert.Equal(HttpStatusCode.NotFound, unknownStop.StatusCode);
        using var unassignedRemove = await SendAsync(HttpMethod.Delete, $"/api/products/v1/{product.Id}/attributes/{colour.Id}");
        Assert.Equal(HttpStatusCode.NotFound, unassignedRemove.StatusCode);
    }

    // Variants of a product without attributes are told apart by their code alone -- once an attribute
    // is added, only variants that have values are compared.
    [Fact]
    public async Task A_product_without_attributes_can_have_several_variants_told_apart_by_code()
    {
        var type = await CreateProductTypeAsync();
        using var currenciesResponse = await SendAsync(HttpMethod.Get, "/api/currencies/v1?pageSize=500");
        var aud = Assert.Single((await PaginatedData<CatalogueCurrencyDto>.ReadAsync(currenciesResponse)).Items, c => c.Code == "AUD");

        var code = $"e2e-{Guid.NewGuid():N}"[..20];
        using var createResponse = await SendAsync(HttpMethod.Post, "/api/products/v1", NewProduct(code, type.Id, [],
            new { code = "standard", name = "Standard", values = Array.Empty<object>(), prices = new[] { Price(aud.Id, 10.00m) } }));
        Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
        var product = await ReadDataAsync<CatalogueProductDto>(createResponse);
        Assert.Empty(product.Attributes);

        using var bulkResponse = await SendAsync(HttpMethod.Post, $"/api/products/v1/{product.Id}/variants", new
        {
            code = "bulk", name = "Bulk", values = Array.Empty<object>(), prices = new[] { Price(aud.Id, 8.00m) }
        });
        Assert.Equal(HttpStatusCode.OK, bulkResponse.StatusCode);
        using var premiumResponse = await SendAsync(HttpMethod.Post, $"/api/products/v1/{product.Id}/variants", new
        {
            code = "premium", name = "Premium", values = Array.Empty<object>()
        });
        Assert.Equal(HttpStatusCode.OK, premiumResponse.StatusCode);
        product = await ReadDataAsync<CatalogueProductDto>(premiumResponse);
        Assert.Equal(["STANDARD", "BULK", "PREMIUM"], product.Variants.Select(v => v.Code));
        Assert.Equal(8.00m, Assert.Single(product.Variants, v => v.Code == "BULK").PriceIn("AUD"));
        var bulk = Assert.Single(product.Variants, v => v.Code == "BULK");
        var premium = Assert.Single(product.Variants, v => v.Code == "PREMIUM");

        // The code is what tells them apart, so it must be its own.
        using var sameCodeResponse = await SendAsync(HttpMethod.Post, $"/api/products/v1/{product.Id}/variants", new
        {
            code = "BULK", name = "Bulk again", values = Array.Empty<object>()
        });
        Assert.Equal(HttpStatusCode.BadRequest, sameCodeResponse.StatusCode);

        // Editing one -- here making it the default -- isn't refused for having the same (no) values.
        using var defaultResponse = await SendAsync(HttpMethod.Put, $"/api/products/v1/{product.Id}/variants/{bulk.Id}", new
        {
            name = "Bulk pack", isActive = true, isDefault = true, values = Array.Empty<object>()
        });
        Assert.Equal(HttpStatusCode.OK, defaultResponse.StatusCode);
        Assert.Equal(bulk.Id, Assert.Single((await ReadDataAsync<CatalogueProductDto>(defaultResponse)).Variants, v => v.IsDefault).Id);

        // An attribute added later: variants without a value aren't compared; ones with values are.
        var tier = await CreateAttributeAsync("tier");
        using var assignResponse = await SendAsync(HttpMethod.Post, $"/api/products/v1/{product.Id}/attributes", new { attributeId = tier.Id });
        Assert.Equal(HttpStatusCode.OK, assignResponse.StatusCode);
        using var renameResponse = await SendAsync(HttpMethod.Put, $"/api/products/v1/{product.Id}/variants/{premium.Id}", new
        {
            name = "Premium pack", isActive = true, isDefault = false, values = Array.Empty<object>()
        });
        Assert.Equal(HttpStatusCode.OK, renameResponse.StatusCode);
        using var bulkValueResponse = await SendAsync(HttpMethod.Put, $"/api/products/v1/{product.Id}/variants/{bulk.Id}", new
        {
            name = "Bulk pack", isActive = true, isDefault = true, values = new[] { Value(tier.Id, "Bulk") }
        });
        Assert.Equal(HttpStatusCode.OK, bulkValueResponse.StatusCode);
        using var duplicateValueResponse = await SendAsync(HttpMethod.Put, $"/api/products/v1/{product.Id}/variants/{premium.Id}", new
        {
            name = "Premium pack", isActive = true, isDefault = false, values = new[] { Value(tier.Id, " bulk ") }
        });
        Assert.Equal(HttpStatusCode.BadRequest, duplicateValueResponse.StatusCode);
    }

    // Changes the SEEDED Credit product -- adds an attribute and a variant, which stay (there is no
    // deleting a variant) but end up inactive, so the default variant every other fact sells is
    // untouched.
    [Fact]
    public async Task A_variant_is_sold_only_in_a_currency_it_has_a_current_price_in()
    {
        using var listResponse = await SendAsync(HttpMethod.Get, "/api/products/v1?pageSize=500");
        var credit = Assert.Single((await PaginatedData<CatalogueProductDto>.ReadAsync(listResponse)).Items, p => p.Code == "CREDIT");
        using var currenciesResponse = await SendAsync(HttpMethod.Get, "/api/currencies/v1?pageSize=500");
        var aud = Assert.Single((await PaginatedData<CatalogueCurrencyDto>.ReadAsync(currenciesResponse)).Items, c => c.Code == "AUD");

        // An attribute value on the new variant, so the sale's snapshot of it can be checked.
        var tier = await CreateAttributeAsync("tier");
        using var assignResponse = await SendAsync(HttpMethod.Post, $"/api/products/v1/{credit.Id}/attributes", new { attributeId = tier.Id });
        Assert.Equal(HttpStatusCode.OK, assignResponse.StatusCode);

        var bulkCode = $"e2e_bulk_{Guid.NewGuid():N}"[..20];
        using var variantResponse = await SendAsync(HttpMethod.Post, $"/api/products/v1/{credit.Id}/variants", new
        {
            code = bulkCode, name = "E2E Bulk", values = new[] { Value(tier.Id, "Bulk") }
        });
        Assert.Equal(HttpStatusCode.OK, variantResponse.StatusCode);
        var bulk = Assert.Single((await ReadDataAsync<CatalogueProductDto>(variantResponse)).Variants, v => v.Code == bulkCode.ToUpperInvariant());

        var consumerId = await CreateConsumerAsync();

        try
        {
            // No current price: not on sale.
            using var unpricedSale = await SellAsync(consumerId, bulk.Id, 10m);
            Assert.Equal(HttpStatusCode.BadRequest, unpricedSale.StatusCode);

            using var priceResponse = await SendAsync(HttpMethod.Post, $"/api/products/v1/{credit.Id}/variants/{bulk.Id}/prices", Price(aud.Id, 0.90m));
            Assert.Equal(HttpStatusCode.OK, priceResponse.StatusCode);

            // Priced in AUD only: not on sale in USD.
            using var usdSale = await SellAsync(consumerId, bulk.Id, 10m, "USD");
            Assert.Equal(HttpStatusCode.BadRequest, usdSale.StatusCode);

            // Priced: sold, with the variant and its attribute values snapshotted onto the sale.
            using var pricedSale = await SellAsync(consumerId, bulk.Id, 10m);
            Assert.Equal(HttpStatusCode.OK, pricedSale.StatusCode);
            var sale = await ReadDataAsync<TransactionDto>(pricedSale);
            Assert.Equal(bulk.Code, sale.VariantCode);
            Assert.Equal(0.90m, sale.UnitPrice);
            Assert.Equal(9.00m, sale.Amount);
            var attribute = Assert.Single(sale.VariantAttributes);
            Assert.Equal(tier.Code, attribute.Code);
            Assert.Equal("Bulk", attribute.Value);

            // Release the hold it took.
            using var cancelResponse = await SendAsync(HttpMethod.Put, $"/api/transactions/v1/{sale.Id}/status", new { status = "Cancelled" });
            Assert.Equal(HttpStatusCode.OK, cancelResponse.StatusCode);
        }
        finally
        {
            using var deactivate = await SendAsync(HttpMethod.Put, $"/api/products/v1/{credit.Id}/variants/{bulk.Id}", new
            {
                name = "E2E Bulk", isActive = false, isDefault = false, values = Array.Empty<object>()
            });
        }

        // Inactive: not on sale either, whatever its price.
        using var inactiveSale = await SellAsync(consumerId, bulk.Id, 10m);
        Assert.Equal(HttpStatusCode.BadRequest, inactiveSale.StatusCode);
    }

    // ── Shared plumbing ────────────────────────────────────────────────────

    private static object Value(Guid attributeId, string value) => new { attributeId, value };

    private static object Price(Guid currencyId, decimal amount) => new { currencyId, amount };

    private static object NewProduct(string code, Guid productTypeId, Guid[] attributeIds, object variant)
        => new { code, name = "E2E Product", description = "Created by the E2E suite.", productTypeId, attributeIds, variant };

    // A type of the test's own, sold per the seeded EACH unit.
    private async Task<CatalogueProductTypeDto> CreateProductTypeAsync()
    {
        using var unitsResponse = await SendAsync(HttpMethod.Get, "/api/unittypes/v1?pageSize=500");
        var each = Assert.Single((await PaginatedData<CatalogueUnitTypeDto>.ReadAsync(unitsResponse)).Items, u => u.Code == "EACH");

        using var typeResponse = await SendAsync(HttpMethod.Post, "/api/producttypes/v1", new
        {
            code = $"e2e_{Guid.NewGuid():N}"[..20], name = "E2E Product Type", unitTypeId = each.Id
        });
        Assert.Equal(HttpStatusCode.OK, typeResponse.StatusCode);
        return await ReadDataAsync<CatalogueProductTypeDto>(typeResponse);
    }

    private async Task<CatalogueAttributeDto> CreateAttributeAsync(string prefix)
    {
        using var response = await SendAsync(HttpMethod.Post, "/api/attributes/v1", new
        {
            code = $"e2e_{prefix}_{Guid.NewGuid():N}"[..24], name = $"E2E {prefix}"
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await ReadDataAsync<CatalogueAttributeDto>(response);
    }

    private async Task<Guid> CreateConsumerAsync()
    {
        var email = $"e2e-products-{Guid.NewGuid():N}@example.com";
        using var response = await SendAsync(HttpMethod.Post, "/api/consumers/v1", new
        {
            email, userName = email, fullName = "E2E Products Consumer", password = "E2ePassw0rd!"
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await ReadDataAsync<ConsumerDto>(response)).Id;
    }

    // An admin credit sale, paid from the admin's own budget in that currency.
    private Task<HttpResponseMessage> SellAsync(Guid consumerId, Guid variantId, decimal points, string currencyCode = "AUD")
        => SendAsync(HttpMethod.Post, "/api/transactions/v1/deposit", new
        {
            toPartyType = "Consumer", toPartyId = consumerId, variantId, currencyCode, points
        });

    private Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, object? body = null)
    {
        var request = NewAuthorizedRequest(method, path, _fx.AdminAccessToken);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, options: JsonDefaults.Options);
        }
        return _fx.BackOfficeApi.SendAsync(request);
    }

    private static async Task<T> ReadDataAsync<T>(HttpResponseMessage response)
    {
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<T>>(JsonDefaults.Options);
        if (body is null || body.Data is null)
        {
            throw new InvalidOperationException($"Response had no data. Status={response.StatusCode}");
        }
        return body.Data;
    }
}
