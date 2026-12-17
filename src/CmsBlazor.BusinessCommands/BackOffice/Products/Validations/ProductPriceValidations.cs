using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Requests;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Constants;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.Validations;

// The checks on a variant's prices, shared by creating a product (with its first variant), adding a
// variant and setting a price.
public static class ProductPriceValidations
{
    // A price must be in an active currency, positive, and representable in that currency -- and a
    // Credit product is never priced in credits (credits can't buy credits). Null when it's valid.
    public static async Task<string> ValidatePriceAsync(
        this ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        Guid productTypeId,
        Guid currencyId,
        decimal amount,
        CancellationToken cancellationToken)
    {
        var currency = await unitOfWork.CurrencyRepository.Query
            .AsNoTracking()
            .Where(c => c.Id == currencyId && c.IsActive)
            .Select(c => new { c.Code, c.DecimalPlaces, c.IsInternal })
            .FirstOrDefaultAsync(cancellationToken);
        if (currency == null)
        {
            return "Price it in an active currency.";
        }

        if (currency.IsInternal && await unitOfWork.ProductTypeRepository.Query
            .AnyAsync(t => t.Id == productTypeId && t.Code == ProductTypeCodes.Credit, cancellationToken))
        {
            return "Credits can't be priced in credits -- price them in a real currency.";
        }

        return CatalogueRules.ValidateAmount(amount, currency.DecimalPlaces, currency.Code);
    }

    // A variant's opening prices: at most one per currency, each valid on its own. Null when they are.
    public static async Task<string> ValidatePricesAsync(
        this ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        Guid productTypeId,
        IReadOnlyCollection<VariantPriceRequest> prices,
        CancellationToken cancellationToken)
    {
        if (prices.Select(p => p.CurrencyId).Distinct().Count() != prices.Count)
        {
            return "Give each currency only one price.";
        }

        foreach (var price in prices)
        {
            var error = await unitOfWork.ValidatePriceAsync(productTypeId, price.CurrencyId, price.Amount, cancellationToken);
            if (error != null)
            {
                return error;
            }
        }

        return null;
    }
}
