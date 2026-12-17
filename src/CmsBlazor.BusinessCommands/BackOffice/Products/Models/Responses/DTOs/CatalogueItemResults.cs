using CmsBlazor.Core.Abstracts;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.Models.Responses.DTOs;

public sealed class CurrencyItemResult : BaseItemResult<CurrencyItemResult>
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Symbol { get; set; } = string.Empty;
    public int DecimalPlaces { get; set; }
    public bool IsInternal { get; set; }
    public bool IsActive { get; set; }
}

// Master data: a unit product types are sold in.
public sealed class UnitTypeItemResult : BaseItemResult<UnitTypeItemResult>
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

public sealed class ProductTypeItemResult : BaseItemResult<ProductTypeItemResult>
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Guid UnitTypeId { get; set; }
    public string UnitTypeCode { get; set; } = string.Empty;
    public string UnitTypeName { get; set; } = string.Empty;
    public bool IsActive { get; set; }

    // Whether any product uses this type -- its unit is locked once one does.
    public bool HasProducts { get; set; }
}

public sealed class AttributeItemResult : BaseItemResult<AttributeItemResult>
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

// A product with everything needed to manage and price it: its attributes, and each variant with
// its attribute values and its current price in each currency it's on sale in (none = not on sale).
public sealed class ProductItemResult : BaseItemResult<ProductItemResult>
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Guid ProductTypeId { get; set; }
    public string ProductTypeCode { get; set; } = string.Empty;
    public string ProductTypeName { get; set; } = string.Empty;

    // Every price below is an amount of its own currency per one of the type's unit.
    public string UnitTypeCode { get; set; } = string.Empty;
    public string UnitTypeName { get; set; } = string.Empty;
    public bool IsActive { get; set; }

    public List<ProductAttributeItemResult> Attributes { get; set; } = [];
    public List<VariantItemResult> Variants { get; set; } = [];
}

public sealed class ProductAttributeItemResult
{
    public Guid AttributeId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}

public sealed class VariantItemResult : BaseItemResult<VariantItemResult>
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
    public bool IsActive { get; set; }
    public List<VariantAttributeValueItemResult> Values { get; set; } = [];

    // One current price per currency it can be paid in, by currency code; empty while it isn't on
    // sale in any.
    public List<VariantCurrentPriceItemResult> CurrentPrices { get; set; } = [];
}

public sealed class VariantCurrentPriceItemResult
{
    public Guid Id { get; set; }
    public Guid CurrencyId { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public bool CurrencyIsInternal { get; set; }
    public bool CurrencyIsActive { get; set; }
    public decimal Amount { get; set; }
    public DateTime EffectiveFrom { get; set; }
}

public sealed class VariantAttributeValueItemResult
{
    public Guid AttributeId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}

// One row of a variant's price history, in one currency.
public sealed class VariantPriceItemResult : BaseItemResult<VariantPriceItemResult>
{
    public Guid CurrencyId { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime EffectiveFrom { get; set; }

    // Null while this is the current price.
    public DateTime? EffectiveTo { get; set; }

    public bool IsCurrent { get; set; }
}
