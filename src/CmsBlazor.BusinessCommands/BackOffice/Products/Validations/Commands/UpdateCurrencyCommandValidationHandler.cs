using CmsBlazor.BusinessCommands.BackOffice.Products.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.Validations.Commands;

// It exists, the internal currency stays active, and no current price gets finer than its decimal places.
public class UpdateCurrencyCommandValidationHandler : BaseCommandHandlerDataValidation<UpdateCurrencyCommand, CurrencyResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public UpdateCurrencyCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        UpdateCurrencyCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateExistsAsync))]
    private async Task<CurrencyResponse> ValidateExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.CurrencyRepository.Query.AnyAsync(c => c.Id == _command.Id, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Currency not found.", ProductCommandHandlerErrorCodes.NotFound);

    // Credits are what top-ups move and estimations are paid in; without it nothing works.
    [CommandDataValidationMethod(2, nameof(ValidateInternalStaysActiveAsync))]
    private async Task<CurrencyResponse> ValidateInternalStaysActiveAsync(CancellationToken cancellationToken)
        => await _unitOfWork.CurrencyRepository.Query.AnyAsync(c => c.Id == _command.Id && c.IsInternal, cancellationToken) && !_command.Request.IsActive
            ? Response.Fail("The internal currency can't be deactivated.", ProductCommandHandlerErrorCodes.ValidationFailed)
            : Response.Ok();

    // Fewer decimal places would make existing prices unrepresentable in their own currency.
    [CommandDataValidationMethod(3, nameof(ValidateDecimalPlacesFitPricesAsync))]
    private async Task<CurrencyResponse> ValidateDecimalPlacesFitPricesAsync(CancellationToken cancellationToken)
    {
        var currency = await _unitOfWork.CurrencyRepository.Query
            .AsNoTracking()
            .Where(c => c.Id == _command.Id)
            .Select(c => new { c.Code, c.DecimalPlaces })
            .FirstAsync(cancellationToken);
        var places = _command.Request.DecimalPlaces;
        if (places >= currency.DecimalPlaces)
        {
            return Response.Ok();
        }

        var finerPriceExists = await _unitOfWork.VariantPriceRepository.Query
            .AnyAsync(p => p.EffectiveTo == null && p.CurrencyId == _command.Id && p.Amount != Math.Round(p.Amount, places), cancellationToken);
        return finerPriceExists
            ? Response.Fail($"Some current {currency.Code} prices use more than {places} decimal places.", ProductCommandHandlerErrorCodes.ValidationFailed)
            : Response.Ok();
    }
}
