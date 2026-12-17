using System.Globalization;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Interfaces.Commands;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.Repositories.Extensions;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.Cms.Constants;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.Validations.Commands;

// Every line's price exists, an adjusted price only ever lowers a line, and estimations are on sale --
// in credits. Whether the consumer HAS the credits is the debit's to decide, in the handler.
public class StoreEstimationCommandValidationHandler : BaseCommandHandlerDataValidation<StoreEstimationCommand, EstimationResponse>
{
    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;

    public StoreEstimationCommandValidationHandler(
        ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork,
        StoreEstimationCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidatePricesExistAsync))]
    private async Task<EstimationResponse> ValidatePricesExistAsync(CancellationToken cancellationToken)
    {
        var priceIds = _command.Items.Select(i => i.LiveNDISSupportItemPriceId).Distinct().ToList();
        var found = await _unitOfWork.NDISSupportItemPriceRepository.Query
            .AsNoTracking()
            .Where(p => priceIds.Contains(p.Id))
            .Select(p => p.Id)
            .ToListAsync(cancellationToken);
        var missingIds = priceIds.Except(found).ToList();
        return missingIds.Count > 0
            ? Response.Fail($"Unknown support item price id(s): {string.Join(", ", missingIds)}.", EstimationCommandHandlerErrorCodes.NotFound)
            : Response.Ok();
    }

    // A consumer-entered price may only lower the line's price, never raise it above the catalogue's own --
    // otherwise the "override" would record a dearer estimate than the catalogue allows. A price with no
    // catalogue limit (RequiresQuote) has nothing to cap against.
    [CommandDataValidationMethod(2, nameof(ValidateAdjustedPricesAsync))]
    private async Task<EstimationResponse> ValidateAdjustedPricesAsync(CancellationToken cancellationToken)
    {
        var adjusted = _command.Items.Where(i => i.PriceLimit.HasValue).ToList();
        if (adjusted.Count == 0)
        {
            return Response.Ok();
        }

        var priceIds = adjusted.Select(i => i.LiveNDISSupportItemPriceId).Distinct().ToList();
        var catalogue = await _unitOfWork.NDISSupportItemPriceRepository.Query
            .AsNoTracking()
            .Where(p => priceIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.PriceLimit, cancellationToken);
        var tooHigh = adjusted.FirstOrDefault(i => catalogue[i.LiveNDISSupportItemPriceId] is { } limit && i.PriceLimit.Value > limit);
        if (tooHigh == null)
        {
            return Response.Ok();
        }

        // Explicit culture -- a bare "C2" format uses the server process's OS/culture settings, not a
        // fixed one, and silently renders "$" as "¤" on a non-en-AU host.
        var catalogueValue = catalogue[tooHigh.LiveNDISSupportItemPriceId].Value.ToString("C2", CultureInfo.GetCultureInfo("en-AU"));
        return Response.Fail(
            $"Adjusted price cannot exceed the catalogue price of {catalogueValue} for this support item price.",
            EstimationCommandHandlerErrorCodes.ValidationFailed);
    }

    // The Estimation product's default variant has a current CREDIT price, while everything it depends on
    // is active -- a price in a real currency isn't what a consumer pays here.
    [CommandDataValidationMethod(3, nameof(ValidateOnSaleAsync))]
    private async Task<EstimationResponse> ValidateOnSaleAsync(CancellationToken cancellationToken)
        => await _unitOfWork.VariantPriceRepository.FindSellableAsync(ProductCodes.Estimation, null, CurrencyCodes.Credit, cancellationToken)
                is { CurrencyIsInternal: true }
            ? Response.Ok()
            : Response.Fail("Estimations are not available right now.", EstimationCommandHandlerErrorCodes.ValidationFailed);
}
