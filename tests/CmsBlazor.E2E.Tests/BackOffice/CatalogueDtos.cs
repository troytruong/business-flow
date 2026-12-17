namespace CmsBlazor.E2E.Tests.BackOffice;

// The product catalogue as the BackOffice API returns it -- shared by the catalogue facts and by the
// PublicSite facts that reprice the seeded products.

internal sealed class CatalogueCurrencyDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Symbol { get; set; } = string.Empty;
    public int DecimalPlaces { get; set; }
    public bool IsInternal { get; set; }
    public bool IsActive { get; set; }
}

internal sealed class CatalogueProductTypeDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public Guid UnitTypeId { get; set; }
    public string UnitTypeCode { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool HasProducts { get; set; }
}

internal sealed class CatalogueUnitTypeDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

internal sealed class CatalogueAttributeDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

internal sealed class CatalogueProductDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Guid ProductTypeId { get; set; }
    public string ProductTypeCode { get; set; } = string.Empty;
    public string CurrencyCode { get; set; } = string.Empty;
    public string UnitTypeCode { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public List<CatalogueProductAttributeDto> Attributes { get; set; } = [];
    public List<CatalogueVariantDto> Variants { get; set; } = [];
}

internal sealed class CatalogueProductAttributeDto
{
    public Guid AttributeId { get; set; }
    public string Code { get; set; } = string.Empty;
}

internal sealed class CatalogueVariantDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
    public bool IsActive { get; set; }
    public List<CatalogueVariantValueDto> Values { get; set; } = [];
    // One per currency it's on sale in; empty = not on sale.
    public List<CatalogueCurrentPriceDto> CurrentPrices { get; set; } = [];

    // Its current price in that currency; null while it isn't on sale in it.
    public decimal? PriceIn(string currencyCode) => CurrentPrices.FirstOrDefault(p => p.CurrencyCode == currencyCode)?.Amount;
}

internal sealed class CatalogueCurrentPriceDto
{
    public Guid Id { get; set; }
    public Guid CurrencyId { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}

internal sealed class CatalogueVariantValueDto
{
    public Guid AttributeId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}

internal sealed class CatalogueVariantPriceDto
{
    public Guid Id { get; set; }
    public Guid CurrencyId { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime? EffectiveTo { get; set; }
    public bool IsCurrent { get; set; }
}
