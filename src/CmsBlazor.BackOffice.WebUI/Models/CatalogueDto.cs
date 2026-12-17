namespace CmsBlazor.BackOffice.WebUI.Models;

// Mirrors CmsBlazor.BusinessCommands.BackOffice.Products.Models.Responses.DTOs -- the product
// catalogue: currencies and unit types (master data), product types (one of each), attributes, and
// products with their variants and prices.

public sealed class CurrencyDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Symbol { get; set; } = string.Empty;
    public int DecimalPlaces { get; set; }
    public bool IsInternal { get; set; }
    public bool IsActive { get; set; }
}

public sealed class ProductTypeDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Guid UnitTypeId { get; set; }
    public string UnitTypeCode { get; set; } = string.Empty;
    public string UnitTypeName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    // The unit is locked once this is true. Currencies are per variant price, not per type.
    public bool HasProducts { get; set; }
}

// Master data: a unit product types are sold in.
public sealed class UnitTypeDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

public sealed class AttributeDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

public sealed class ProductDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Guid ProductTypeId { get; set; }
    public string ProductTypeCode { get; set; } = string.Empty;
    public string ProductTypeName { get; set; } = string.Empty;
    // Every price on this product is an amount of its own currency per one of this unit.
    public string UnitTypeCode { get; set; } = string.Empty;
    public string UnitTypeName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public List<ProductAttributeDto> Attributes { get; set; } = [];
    public List<VariantDto> Variants { get; set; } = [];
}

public sealed class ProductAttributeDto
{
    public Guid AttributeId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}

public sealed class VariantDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
    public bool IsActive { get; set; }
    public List<VariantAttributeValueDto> Values { get; set; } = [];
    // One per currency it's on sale in, by code; empty = not on sale.
    public List<VariantCurrentPriceDto> CurrentPrices { get; set; } = [];
}

public sealed class VariantCurrentPriceDto
{
    public Guid Id { get; set; }
    public Guid CurrencyId { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public bool CurrencyIsInternal { get; set; }
    public bool CurrencyIsActive { get; set; }
    public decimal Amount { get; set; }
    public DateTime EffectiveFrom { get; set; }
}

public sealed class VariantAttributeValueDto
{
    public Guid AttributeId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}

// One row of a variant's price history, in one currency.
public sealed class VariantPriceDto
{
    public Guid Id { get; set; }
    public Guid CurrencyId { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime EffectiveFrom { get; set; }
    public DateTime? EffectiveTo { get; set; }
    public bool IsCurrent { get; set; }
}

// ── Requests ────────────────────────────────────────────────────────────────

public sealed class CurrencyRequestDto
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Symbol { get; set; } = string.Empty;
    public int DecimalPlaces { get; set; } = 2;
    public bool IsActive { get; set; } = true;
}

public sealed class ProductTypeRequestDto
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Guid UnitTypeId { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class NamedCodeRequestDto
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}

public sealed class CreateProductRequestDto
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Guid ProductTypeId { get; set; }
    public List<Guid> AttributeIds { get; set; } = [];
    public CreateVariantRequestDto Variant { get; set; } = new();
}

public sealed class UpdateProductRequestDto
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

public sealed class CreateVariantRequestDto
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public List<AttributeValueRequestDto> Values { get; set; } = [];
    // At most one per currency. At least one for a product's first variant; a later one may start
    // unpriced (not on sale).
    public List<VariantPriceRequestDto> Prices { get; set; } = [];
    public bool IsDefault { get; set; }
}

public sealed class UpdateVariantRequestDto
{
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool IsDefault { get; set; }
    // Set per attribute; an empty Value clears it.
    public List<AttributeValueRequestDto> Values { get; set; } = [];
}

public sealed class VariantPriceRequestDto
{
    public Guid CurrencyId { get; set; }
    public decimal Amount { get; set; }
}

public sealed class AttributeValueRequestDto
{
    public Guid AttributeId { get; set; }
    public string Value { get; set; } = string.Empty;
}
