using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CmsBlazor.BackOffice.WebUI.Models;

namespace CmsBlazor.BackOffice.WebUI.Tests;

public sealed record RecordedRequest(HttpMethod Method, string Path, string? Body)
{
    public JsonElement Json => JsonDocument.Parse(Body!).RootElement;
}

// A small in-memory stand-in for the BackOffice catalogue API (currencies, unit types, product types,
// attributes, products with variants and prices), seeded like a fresh database: the internal CREDIT
// currency and AUD, the EACH and HOUR units, the ESTIMATION type (per Each) and the Estimation
// product with its STANDARD default variant priced at 10 CR (a price per currency, like the API). It records every request and applies changes the way the API does, so a
// page's follow-up render reflects them.
public sealed class FakeCatalogueApi : HttpMessageHandler
{
    public static readonly Guid CreditCurrencyId = Guid.Parse("10000000-0000-0000-0000-000000000001");
    public static readonly Guid AudId = Guid.Parse("10000000-0000-0000-0000-000000000002");
    public static readonly Guid EstimationTypeId = Guid.Parse("20000000-0000-0000-0000-000000000001");
    public static readonly Guid EachId = Guid.Parse("30000000-0000-0000-0000-000000000001");
    public static readonly Guid HourId = Guid.Parse("30000000-0000-0000-0000-000000000002");
    public static readonly Guid SizeId = Guid.Parse("40000000-0000-0000-0000-000000000001");
    public static readonly Guid EstimationId = Guid.Parse("50000000-0000-0000-0000-000000000001");
    public static readonly Guid StandardId = Guid.Parse("60000000-0000-0000-0000-000000000001");

    public List<RecordedRequest> Requests { get; } = [];

    public List<CurrencyDto> Currencies { get; } =
    [
        new() { Id = CreditCurrencyId, Code = "CREDIT", Name = "Credit", Symbol = "CR", DecimalPlaces = 2, IsInternal = true, IsActive = true },
        new() { Id = AudId, Code = "AUD", Name = "Australian Dollar", Symbol = "$", DecimalPlaces = 2, IsActive = true }
    ];

    public List<UnitTypeDto> UnitTypes { get; } =
    [
        new() { Id = EachId, Code = "EACH", Name = "Each", IsActive = true },
        new() { Id = HourId, Code = "HOUR", Name = "Hour", IsActive = true }
    ];

    public List<ProductTypeDto> Types { get; } =
    [
        new()
        {
            Id = EstimationTypeId, Code = "ESTIMATION", Name = "Estimation",
            UnitTypeId = EachId, UnitTypeCode = "EACH", UnitTypeName = "Each", IsActive = true, HasProducts = true
        }
    ];

    public List<AttributeDto> Attributes { get; } = [new() { Id = SizeId, Code = "SIZE", Name = "Size", IsActive = true }];

    public List<ProductDto> Products { get; } =
    [
        new()
        {
            Id = EstimationId, Code = "ESTIMATION", Name = "Estimation", ProductTypeId = EstimationTypeId, ProductTypeCode = "ESTIMATION",
            ProductTypeName = "Estimation", UnitTypeCode = "EACH", UnitTypeName = "Each", IsActive = true,
            Variants =
            [
                new()
                {
                    Id = StandardId, Code = "STANDARD", Name = "Standard", IsDefault = true, IsActive = true,
                    CurrentPrices = [new() { Id = Guid.NewGuid(), CurrencyId = CreditCurrencyId, CurrencyCode = "CREDIT", CurrencyIsInternal = true, CurrencyIsActive = true, Amount = 10m }]
                }
            ]
        }
    ];

    public List<VariantPriceDto> PriceHistory { get; } =
    [
        new() { Id = Guid.NewGuid(), CurrencyId = CreditCurrencyId, CurrencyCode = "CREDIT", Amount = 10m, EffectiveFrom = DateTime.UtcNow.AddDays(-1), IsCurrent = true }
    ];

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var path = request.RequestUri!.AbsolutePath;
        var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
        Requests.Add(new RecordedRequest(request.Method, path, body));
        var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);

        if (request.Method == HttpMethod.Get)
        {
            return path switch
            {
                "/api/currencies/v1" => Page(Currencies),
                "/api/unittypes/v1" => Page(UnitTypes),
                "/api/producttypes/v1" => Page(Types),
                "/api/attributes/v1" => Page(Attributes),
                "/api/products/v1" => Page(Products),
                _ when path.EndsWith("/prices") => Page(PriceHistory.OrderByDescending(p => p.EffectiveFrom).ToList()),
                _ when segments is ["api", "products", "v1", var id] => Json(Products.Single(p => p.Id == Guid.Parse(id))),
                _ => new HttpResponseMessage(HttpStatusCode.NotFound)
            };
        }

        if (request.Method == HttpMethod.Delete && segments is ["api", "products", "v1", var pid, "variants", var vid, "prices", var cid])
        {
            var variant = Products.Single(p => p.Id == Guid.Parse(pid)).Variants.Single(v => v.Id == Guid.Parse(vid));
            variant.CurrentPrices.RemoveAll(p => p.CurrencyId == Guid.Parse(cid));
            foreach (var open in PriceHistory.Where(p => p.IsCurrent && p.CurrencyId == Guid.Parse(cid)))
            {
                open.IsCurrent = false;
                open.EffectiveTo = DateTime.UtcNow;
            }
            return Json(Products.Single(p => p.Id == Guid.Parse(pid)));
        }

        var json = body is null ? default : JsonDocument.Parse(body).RootElement;

        switch (segments)
        {
            case ["api", "currencies", "v1"]:
            {
                var currency = new CurrencyDto
                {
                    Id = Guid.NewGuid(), Code = json.GetProperty("code").GetString()!.ToUpperInvariant(),
                    Name = json.GetProperty("name").GetString()!, DecimalPlaces = json.GetProperty("decimalPlaces").GetInt32(), IsActive = true
                };
                Currencies.Add(currency);
                return Json(currency);
            }
            case ["api", "attributes", "v1"]:
            {
                var attribute = new AttributeDto
                {
                    Id = Guid.NewGuid(), Code = json.GetProperty("code").GetString()!.ToUpperInvariant(), Name = json.GetProperty("name").GetString()!, IsActive = true
                };
                Attributes.Add(attribute);
                return Json(attribute);
            }
            case ["api", "unittypes", "v1"]:
            {
                var unit = new UnitTypeDto
                {
                    Id = Guid.NewGuid(), Code = json.GetProperty("code").GetString()!.ToUpperInvariant(), Name = json.GetProperty("name").GetString()!, IsActive = true
                };
                UnitTypes.Add(unit);
                return Json(unit);
            }
            case ["api", "producttypes", "v1"]:
            {
                var unit = UnitTypes.Single(u => u.Id == json.GetProperty("unitTypeId").GetGuid());
                var type = new ProductTypeDto
                {
                    Id = Guid.NewGuid(), Code = json.GetProperty("code").GetString()!.ToUpperInvariant(), Name = json.GetProperty("name").GetString()!,
                    UnitTypeId = unit.Id, UnitTypeCode = unit.Code, UnitTypeName = unit.Name, IsActive = true
                };
                Types.Add(type);
                return Json(type);
            }
            case ["api", "products", "v1"]:
            {
                var product = new ProductDto
                {
                    Id = Guid.NewGuid(), Code = json.GetProperty("code").GetString()!.ToUpperInvariant(), Name = json.GetProperty("name").GetString()!,
                    ProductTypeId = json.GetProperty("productTypeId").GetGuid(), IsActive = true
                };
                Products.Add(product);
                return Json(product);
            }
            case ["api", "products", "v1", var productId, "variants"]:
            {
                var product = Products.Single(p => p.Id == Guid.Parse(productId));
                product.Variants.Add(new VariantDto
                {
                    Id = Guid.NewGuid(), Code = json.GetProperty("code").GetString()!.ToUpperInvariant(), Name = json.GetProperty("name").GetString()!,
                    IsActive = true, CurrentPrices = ReadPrices(json)
                });
                return Json(product);
            }
            case ["api", "products", "v1", var productId, "variants", var variantId, "prices"]:
            {
                // Only that currency's price changes -- the others are left alone.
                var product = Products.Single(p => p.Id == Guid.Parse(productId));
                var currency = Currencies.Single(c => c.Id == json.GetProperty("currencyId").GetGuid());
                var amount = json.GetProperty("amount").GetDecimal();
                var now = DateTime.UtcNow;
                foreach (var open in PriceHistory.Where(p => p.IsCurrent && p.CurrencyId == currency.Id))
                {
                    open.IsCurrent = false;
                    open.EffectiveTo = now;
                }
                PriceHistory.Add(new VariantPriceDto { Id = Guid.NewGuid(), CurrencyId = currency.Id, CurrencyCode = currency.Code, Amount = amount, EffectiveFrom = now, IsCurrent = true });
                var variant = product.Variants.Single(v => v.Id == Guid.Parse(variantId));
                variant.CurrentPrices.RemoveAll(p => p.CurrencyId == currency.Id);
                variant.CurrentPrices.Add(new() { Id = Guid.NewGuid(), CurrencyId = currency.Id, CurrencyCode = currency.Code, CurrencyIsInternal = currency.IsInternal, CurrencyIsActive = true, Amount = amount, EffectiveFrom = now });
                variant.CurrentPrices.Sort((a, b) => string.CompareOrdinal(a.CurrencyCode, b.CurrencyCode));
                return Json(product);
            }
        }

        return new HttpResponseMessage(HttpStatusCode.NotFound);
    }

    private List<VariantCurrentPriceDto> ReadPrices(JsonElement variant)
        => variant.TryGetProperty("prices", out var prices)
            ? prices.EnumerateArray()
                .Select(p => Currencies.Single(c => c.Id == p.GetProperty("currencyId").GetGuid()) is var currency
                    ? new VariantCurrentPriceDto { Id = Guid.NewGuid(), CurrencyId = currency.Id, CurrencyCode = currency.Code, CurrencyIsInternal = currency.IsInternal, CurrencyIsActive = true, Amount = p.GetProperty("amount").GetDecimal() }
                    : null!)
                .ToList()
            : [];

    private static HttpResponseMessage Json<T>(T data)
        => new(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new ApiResponse<T> { Success = true, Data = data }, options: JsonDefaults.Options)
        };

    // A list endpoint answers a page, not a bare list.
    private static HttpResponseMessage Page<T>(IEnumerable<T> items)
    {
        var list = items.ToList();
        return new(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(
                new PaginatedApiResponse<T> { Success = true, Data = new PaginatedData<T> { Items = list, TotalCount = list.Count, TotalFilteredCount = list.Count } },
                options: JsonDefaults.Options)
        };
    }
}
