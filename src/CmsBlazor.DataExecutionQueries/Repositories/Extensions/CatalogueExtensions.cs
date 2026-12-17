using System.Text.Json;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.DataExecutionQueries.Repositories.Extensions;

// Everything a transaction needs to know about what it sells, resolved from the catalogue in one
// read: the product, its type, the variant and its attribute values, the type's unit, and the
// variant's current price IN THE CURRENCY BEING PAID (an amount of that currency per one unit).
public sealed record SellableUnit(
    Guid ProductId,
    string ProductCode,
    string ProductName,
    string ProductTypeCode,
    string ProductTypeName,
    Guid VariantId,
    string VariantCode,
    string VariantName,
    IReadOnlyList<SellableAttributeValue> AttributeValues,
    string UnitTypeCode,
    string UnitTypeName,
    decimal UnitPrice,
    string CurrencyCode,
    bool CurrencyIsInternal)
{
    // Copies what was sold onto the transaction -- a snapshot, never a link: the transaction must
    // read as it happened whatever later happens to the catalogue. Amount = UnitPrice * Quantity.
    public void SnapshotInto(TransactionEntity transaction, decimal quantity)
    {
        transaction.Quantity = quantity;
        transaction.UnitPrice = UnitPrice;
        transaction.Amount = UnitPrice * quantity;
        transaction.CurrencyCode = CurrencyCode;
        transaction.ProductCode = ProductCode;
        transaction.ProductName = ProductName;
        transaction.ProductTypeCode = ProductTypeCode;
        transaction.ProductTypeName = ProductTypeName;
        transaction.VariantCode = VariantCode;
        transaction.VariantName = VariantName;
        transaction.VariantAttributes = JsonSerializer.Serialize(AttributeValues.Select(v => new { code = v.Code, name = v.Name, value = v.Value }));
        transaction.UnitTypeCode = UnitTypeCode;
        transaction.UnitTypeName = UnitTypeName;
    }
}

public sealed record SellableAttributeValue(string Code, string Name, string Value);

// What a transaction moves on one balance: which account, and how much of what it holds (money for a
// budget, credits for a consumer).
public sealed record LedgerMovement(LedgerAccount Account, decimal Amount);

// What the catalogue sells and what a sale moves -- shared by the BackOffice (credit sales, campaign
// rewards) and the PublicSite (estimation purchases, credit purchases, the prices consumers see),
// hence generic over the identity type.
public static class CatalogueExtensions
{
    // The current prices of a product's variant that's ON SALE, in every currency it's on sale in. A
    // variant is on sale only while EVERYTHING it depends on is active -- the variant, its product,
    // the product type and its unit, and the currency -- and it has a current price there. It's
    // priced separately in each currency it can be paid in; nothing converts between them.
    //
    // variantId null picks the product's DEFAULT variant (what creating an estimation buys).
    public static IQueryable<VariantPriceEntity> OnSale<TUserIdentity>(
        this IVariantPriceRepository<TUserIdentity> prices,
        string productCode,
        Guid? variantId)
        where TUserIdentity : IdentityUser<Guid>
    {
        var onSale = prices.Query.Where(p => p.EffectiveTo == null
            && p.Currency.IsActive
            && p.Variant.IsActive
            && p.Variant.Product.Code == productCode && p.Variant.Product.IsActive
            && p.Variant.Product.ProductType.IsActive
            && p.Variant.Product.ProductType.UnitType.IsActive);

        return variantId is { } id
            ? onSale.Where(p => p.VariantId == id)
            : onSale.Where(p => p.Variant.IsDefault);
    }

    // The variant on sale in `currencyCode` (see OnSale), as a transaction snapshots it. Null means not
    // on sale in that currency.
    public static async Task<SellableUnit> FindSellableAsync<TUserIdentity>(
        this IVariantPriceRepository<TUserIdentity> prices,
        string productCode,
        Guid? variantId,
        string currencyCode,
        CancellationToken cancellationToken)
        where TUserIdentity : IdentityUser<Guid>
    {
        var code = (currencyCode ?? string.Empty).Trim().ToUpperInvariant();
        if (code.Length == 0)
        {
            return null;
        }

        var row = await prices
            .OnSale(productCode, variantId)
            .AsNoTracking()
            .Where(p => p.Currency.Code == code)
            .Select(p => new
            {
                p.Variant.ProductId,
                ProductCode = p.Variant.Product.Code,
                ProductName = p.Variant.Product.Name,
                ProductTypeCode = p.Variant.Product.ProductType.Code,
                ProductTypeName = p.Variant.Product.ProductType.Name,
                p.VariantId,
                VariantCode = p.Variant.Code,
                VariantName = p.Variant.Name,
                Values = p.Variant.AttributeValues
                    .OrderBy(v => v.Attribute.Code)
                    .Select(v => new SellableAttributeValue(v.Attribute.Code, v.Attribute.Name, v.Value))
                    .ToList(),
                UnitTypeCode = p.Variant.Product.ProductType.UnitType.Code,
                UnitTypeName = p.Variant.Product.ProductType.UnitType.Name,
                p.Amount,
                CurrencyCode = p.Currency.Code,
                CurrencyIsInternal = p.Currency.IsInternal
            })
            .FirstOrDefaultAsync(cancellationToken);

        return row == null
            ? null
            : new SellableUnit(
                row.ProductId, row.ProductCode, row.ProductName, row.ProductTypeCode, row.ProductTypeName,
                row.VariantId, row.VariantCode, row.VariantName, row.Values,
                row.UnitTypeCode, row.UnitTypeName, row.Amount, row.CurrencyCode, row.CurrencyIsInternal);
    }

    // What a transaction moves for ONE of its parties -- each side in its own units:
    // - a back-office account's side is its BUDGET, which holds MONEY: the transaction's Amount, in the
    //   transaction's currency (the budget's balance in that currency). A transaction in credits can't
    //   move a budget, so that party gets null.
    // - a consumer's side is their CREDITS: in the internal currency (an estimation purchase) the
    //   price IS credits, so Amount moves; in a real currency (a credit sale) the money is paid by a
    //   budget or from outside the system, and the consumer receives Quantity points, one credit each.
    public static async Task<LedgerMovement> LedgerMovementAsync<TUserIdentity>(
        this ICurrencyRepository<TUserIdentity> currencies,
        TransactionEntity transaction,
        PartyType partyType,
        Guid partyId,
        CancellationToken cancellationToken)
        where TUserIdentity : IdentityUser<Guid>
    {
        var isInternal = string.IsNullOrEmpty(transaction.CurrencyCode)
            || await currencies.Query
                .AsNoTracking()
                .Where(c => c.Code == transaction.CurrencyCode)
                .Select(c => c.IsInternal)
                .FirstOrDefaultAsync(cancellationToken);

        if (partyType == PartyType.BackOfficeUser)
        {
            return isInternal ? null : new LedgerMovement(LedgerAccount.Budget(partyId, transaction.CurrencyCode), transaction.Amount);
        }

        return new LedgerMovement(LedgerAccount.Credits(partyId), isInternal ? transaction.Amount : transaction.Quantity);
    }
}
