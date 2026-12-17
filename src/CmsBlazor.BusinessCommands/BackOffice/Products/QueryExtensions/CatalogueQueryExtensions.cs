using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Responses.DTOs;
using CmsBlazor.Database.Cms.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.QueryExtensions;

// The read side of the catalogue feature -- projections executed by its queries and by every
// command (each answers with the item it changed, read back fresh).
public static class CatalogueQueryExtensions
{
    public static IQueryable<CurrencyItemResult> ToItemResultQueryable(this IQueryable<CurrencyEntity> currencies)
        => currencies.Select(c => new CurrencyItemResult
        {
            Id = c.Id,
            Code = c.Code,
            Name = c.Name,
            Symbol = c.Symbol,
            DecimalPlaces = c.DecimalPlaces,
            IsInternal = c.IsInternal,
            IsActive = c.IsActive,
            CreatedDate = c.CreatedDate,
            ModifiedDate = c.ModifiedDate
        });

    public static IQueryable<AttributeItemResult> ToItemResultQueryable(this IQueryable<AttributeEntity> attributes)
        => attributes.Select(a => new AttributeItemResult
        {
            Id = a.Id,
            Code = a.Code,
            Name = a.Name,
            IsActive = a.IsActive,
            CreatedDate = a.CreatedDate,
            ModifiedDate = a.ModifiedDate
        });

    public static IQueryable<UnitTypeItemResult> ToItemResultQueryable(this IQueryable<UnitTypeEntity> unitTypes)
        => unitTypes.Select(u => new UnitTypeItemResult
        {
            Id = u.Id,
            Code = u.Code,
            Name = u.Name,
            IsActive = u.IsActive,
            CreatedDate = u.CreatedDate,
            ModifiedDate = u.ModifiedDate
        });

    // Projected, so the unit needs no Include.
    public static IQueryable<ProductTypeItemResult> ToItemResultQueryable(
        this IQueryable<ProductTypeEntity> productTypes,
        IQueryable<ProductEntity> products)
        => productTypes.Select(t => new ProductTypeItemResult
        {
            Id = t.Id,
            Code = t.Code,
            Name = t.Name,
            Description = t.Description,
            UnitTypeId = t.UnitTypeId,
            UnitTypeCode = t.UnitType.Code,
            UnitTypeName = t.UnitType.Name,
            IsActive = t.IsActive,
            HasProducts = products.Any(p => p.ProductTypeId == t.Id),
            CreatedDate = t.CreatedDate,
            ModifiedDate = t.ModifiedDate
        });

    // A product with its attributes (by code), its variants (default first, then by code) -- each
    // with its values in the product's attribute order (an attribute assigned after the variant was
    // created has no value until an admin sets one) and its current price in each currency -- one
    // projection, split into a few queries, so a list costs the same few round trips as one.
    public static IQueryable<ProductItemResult> ToItemResultQueryable(this IQueryable<ProductEntity> products)
        => products
            .Select(p => new ProductItemResult
            {
                Id = p.Id,
                Code = p.Code,
                Name = p.Name,
                Description = p.Description,
                ProductTypeId = p.ProductTypeId,
                ProductTypeCode = p.ProductType.Code,
                ProductTypeName = p.ProductType.Name,
                UnitTypeCode = p.ProductType.UnitType.Code,
                UnitTypeName = p.ProductType.UnitType.Name,
                IsActive = p.IsActive,
                CreatedDate = p.CreatedDate,
                ModifiedDate = p.ModifiedDate,
                Attributes = p.Attributes
                    .OrderBy(a => a.Attribute.Code)
                    .Select(a => new ProductAttributeItemResult { AttributeId = a.AttributeId, Code = a.Attribute.Code, Name = a.Attribute.Name })
                    .ToList(),
                Variants = p.Variants
                    .OrderByDescending(v => v.IsDefault)
                    .ThenBy(v => v.Code)
                    .Select(v => new VariantItemResult
                    {
                        Id = v.Id,
                        CreatedDate = v.CreatedDate,
                        ModifiedDate = v.ModifiedDate,
                        Code = v.Code,
                        Name = v.Name,
                        IsDefault = v.IsDefault,
                        IsActive = v.IsActive,
                        Values = v.AttributeValues
                            .Where(x => p.Attributes.Any(a => a.AttributeId == x.AttributeId))
                            .OrderBy(x => x.Attribute.Code)
                            .Select(x => new VariantAttributeValueItemResult
                            {
                                AttributeId = x.AttributeId,
                                Code = x.Attribute.Code,
                                Name = x.Attribute.Name,
                                Value = x.Value
                            })
                            .ToList(),
                        CurrentPrices = v.Prices
                            .Where(price => price.EffectiveTo == null)
                            .OrderBy(price => price.Currency.Code)
                            .Select(price => new VariantCurrentPriceItemResult
                            {
                                Id = price.Id,
                                CurrencyId = price.CurrencyId,
                                CurrencyCode = price.Currency.Code,
                                CurrencyIsInternal = price.Currency.IsInternal,
                                CurrencyIsActive = price.Currency.IsActive,
                                Amount = price.Amount,
                                EffectiveFrom = price.EffectiveFrom
                            })
                            .ToList()
                    })
                    .ToList()
            })
            .AsSplitQuery();

    // One product's variants on their own (GET .../variants): the same shape as ProductItemResult.Variants.
    public static IQueryable<VariantItemResult> ToItemResultQueryable(this IQueryable<ProductVariantEntity> variants)
        => variants
            .Select(v => new VariantItemResult
            {
                Id = v.Id,
                CreatedDate = v.CreatedDate,
                ModifiedDate = v.ModifiedDate,
                Code = v.Code,
                Name = v.Name,
                IsDefault = v.IsDefault,
                IsActive = v.IsActive,
                Values = v.AttributeValues
                    .Where(x => v.Product.Attributes.Any(a => a.AttributeId == x.AttributeId))
                    .OrderBy(x => x.Attribute.Code)
                    .Select(x => new VariantAttributeValueItemResult
                    {
                        AttributeId = x.AttributeId,
                        Code = x.Attribute.Code,
                        Name = x.Attribute.Name,
                        Value = x.Value
                    })
                    .ToList(),
                CurrentPrices = v.Prices
                    .Where(price => price.EffectiveTo == null)
                    .OrderBy(price => price.Currency.Code)
                    .Select(price => new VariantCurrentPriceItemResult
                    {
                        Id = price.Id,
                        CurrencyId = price.CurrencyId,
                        CurrencyCode = price.Currency.Code,
                        CurrencyIsInternal = price.Currency.IsInternal,
                        CurrencyIsActive = price.Currency.IsActive,
                        Amount = price.Amount,
                        EffectiveFrom = price.EffectiveFrom
                    })
                    .ToList()
            })
            .AsSplitQuery();

    // A variant's price history (GET .../prices): current and closed prices alike.
    public static IQueryable<VariantPriceItemResult> ToItemResultQueryable(this IQueryable<VariantPriceEntity> prices)
        => prices.Select(p => new VariantPriceItemResult
        {
            Id = p.Id,
            CreatedDate = p.CreatedDate,
            ModifiedDate = p.ModifiedDate,
            CurrencyId = p.CurrencyId,
            CurrencyCode = p.Currency.Code,
            Amount = p.Amount,
            EffectiveFrom = p.EffectiveFrom,
            EffectiveTo = p.EffectiveTo,
            IsCurrent = p.EffectiveTo == null
        });
}
