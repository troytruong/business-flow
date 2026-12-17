using System.ComponentModel.DataAnnotations;
using CmsBlazor.BusinessCommands.BackOffice.Products.Validations;
using CmsBlazor.Core.Attributes.Validations;
namespace CmsBlazor.BusinessCommands.BackOffice.Products.Models.Requests;

// ── Currencies ─────────────────────────────────────────────────────────────

public class CreateCurrencyRequest
{
    // ISO 4217 (AUD, USD) -- stored upper-cased, unique, never changes.
    [Code(16)]
    public string Code { get; set; } = string.Empty;

    [RequiredText(128)]
    public string Name { get; set; } = string.Empty;

    [OptionalText(8)]
    public string Symbol { get; set; } = string.Empty;

    // Prices are stored to 2 decimal places.
    [Range(0, 2, ErrorMessage = "Decimal places must be between 0 and 2.")]
    public int DecimalPlaces { get; set; } = 2;

    // Only ever one internal currency (CREDIT, seeded), and it never changes -- so creating another
    // is refused.
    [AllowedValues(false, ErrorMessage = "There is already an internal currency, and there can only be one.")]
    public bool IsInternal { get; set; }
}

// Code and IsInternal never change.
public class UpdateCurrencyRequest
{
    [RequiredText(128)]
    public string Name { get; set; } = string.Empty;

    [OptionalText(8)]
    public string Symbol { get; set; } = string.Empty;

    [Range(0, 2, ErrorMessage = "Decimal places must be between 0 and 2.")]
    public int DecimalPlaces { get; set; } = 2;

    public bool IsActive { get; set; }
}

// ── Unit types (master data) ───────────────────────────────────────────────

public class CreateUnitTypeRequest
{
    // Unique, never changes.
    [Code(64)]
    public string Code { get; set; } = string.Empty;

    [RequiredText(256)]
    public string Name { get; set; } = string.Empty;
}

// Code never changes.
public class UpdateUnitTypeRequest
{
    [RequiredText(256)]
    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; }
}

// ── Product types ──────────────────────────────────────────────────────────

public class CreateProductTypeRequest
{
    [Code(64)]
    public string Code { get; set; } = string.Empty;

    [RequiredText(256)]
    public string Name { get; set; } = string.Empty;

    [OptionalText(2048)]
    public string Description { get; set; } = string.Empty;

    // The ONE unit this type's products are priced and sold in. What they're paid in is set per
    // variant price, in as many currencies as needed.
    public Guid UnitTypeId { get; set; }
}

// Code never changes; the unit can change only while the type has no products.
public class UpdateProductTypeRequest
{
    [RequiredText(256)]
    public string Name { get; set; } = string.Empty;

    [OptionalText(2048)]
    public string Description { get; set; } = string.Empty;

    public Guid UnitTypeId { get; set; }
    public bool IsActive { get; set; }
}

// ── Attributes ─────────────────────────────────────────────────────────────

public class CreateAttributeRequest
{
    [Code(64)]
    public string Code { get; set; } = string.Empty;

    [RequiredText(256)]
    public string Name { get; set; } = string.Empty;
}

public class UpdateAttributeRequest
{
    [RequiredText(256)]
    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; }
}

// ── Products, variants, prices ─────────────────────────────────────────────

public class CreateProductRequest : IValidatableObject
{
    // How code finds the product (see ProductCodes) -- stored upper-cased, unique, never changed.
    [Code(64)]
    public string Code { get; set; } = string.Empty;

    [RequiredText(256)]
    public string Name { get; set; } = string.Empty;

    [OptionalText(2048)]
    public string Description { get; set; } = string.Empty;

    // Never changes: its variants are priced per one of this type's unit.
    public Guid ProductTypeId { get; set; }

    // The attributes every variant of this product carries.
    public List<Guid> AttributeIds { get; set; } = [];

    // A product is always created WITH its first variant (which becomes its default) and that
    // variant's price, so it is never unsellable by construction.
    [Required(ErrorMessage = "The first variant is required.")]
    public CreateVariantRequest Variant { get; set; } = new();

    // Its attributes are listed here, so its first variant's values can be checked against them
    // without the database.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var attributeIds = AttributeIds ?? [];
        if (attributeIds.Distinct().Count() != attributeIds.Count)
        {
            yield return new ValidationResult("Each attribute can be assigned only once.", [nameof(AttributeIds)]);
        }

        if (Variant == null)
        {
            yield break;
        }

        if (CatalogueRules.ValidateNewVariantValues(attributeIds, Variant.Values ?? []) is { } valuesError)
        {
            yield return new ValidationResult(valuesError, [nameof(Variant)]);
        }

        if (Variant.Prices is null or { Count: 0 })
        {
            yield return new ValidationResult("The first variant needs a price.", [nameof(Variant)]);
        }
    }
}

// Code and ProductTypeId never change; attributes, variants and prices have their own endpoints.
public class UpdateProductRequest
{
    [RequiredText(256)]
    public string Name { get; set; } = string.Empty;

    [OptionalText(2048)]
    public string Description { get; set; } = string.Empty;

    public bool IsActive { get; set; }
}

public class AssignProductAttributeRequest
{
    public Guid AttributeId { get; set; }
}

public class CreateVariantRequest : IValidatableObject
{
    // Unique within its product, never changes.
    [Code(64)]
    public string Code { get; set; } = string.Empty;

    [RequiredText(256)]
    public string Name { get; set; } = string.Empty;

    // Exactly one value for EVERY attribute of the product.
    public List<AttributeValueRequest> Values { get; set; } = [];

    // Its opening prices, at most one per currency, each per one of the type's unit. At least one
    // is required for a product's first variant; a later variant may start unpriced, i.e. not yet on
    // sale. More currencies can be priced later.
    public List<VariantPriceRequest> Prices { get; set; } = [];

    // Make this the product's default variant (the product's first variant always is).
    public bool IsDefault { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var prices = Prices ?? [];
        if (prices.Select(p => p.CurrencyId).Distinct().Count() != prices.Count)
        {
            yield return new ValidationResult("Give each currency only one price.", [nameof(Prices)]);
        }
    }
}

// Code never changes.
public class UpdateVariantRequest : IValidatableObject
{
    [RequiredText(256)]
    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    // true makes this the default (the previous default stops being one). A default can't be
    // unset directly -- make another variant the default instead.
    public bool IsDefault { get; set; }

    // Set per attribute: attributes not listed keep their value, and an empty Value clears one.
    public List<AttributeValueRequest> Values { get; set; } = [];

    // Whether those attributes are the product's own is checked against the database
    // (UpdateVariantCommandValidationHandler).
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var values = Values ?? [];
        if (values.Select(v => v.AttributeId).Distinct().Count() != values.Count)
        {
            yield return new ValidationResult("Each attribute can have only one value.", [nameof(Values)]);
        }

        if (values.Any(v => (v.Value ?? string.Empty).Trim().Length > 512))
        {
            yield return new ValidationResult("An attribute value must be at most 512 characters.", [nameof(Values)]);
        }
    }
}

public class AttributeValueRequest
{
    public Guid AttributeId { get; set; }
    public string Value { get; set; } = string.Empty;
}

// A price in one currency, per one of the product type's unit; greater than zero.
public class VariantPriceRequest
{
    public Guid CurrencyId { get; set; }

    [Positive("Price must be greater than zero.")]
    public decimal Amount { get; set; }
}

// A variant's new price IN ONE CURRENCY, per one of the type's unit; greater than zero. Setting one
// closes the variant's current price in that currency -- a price is never edited in place -- and
// leaves its prices in other currencies alone. A currency it had no price in starts being on sale.
public class SetVariantPriceRequest
{
    public Guid CurrencyId { get; set; }

    [Positive("Price must be greater than zero.")]
    public decimal Amount { get; set; }
}
