using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Validations.Commands;

// It exists, its support item exists, and no OTHER price holds that item and jurisdiction.
public class UpdateNDISSupportItemPriceCommandValidationHandler : BaseCommandHandlerDataValidation<UpdateNDISSupportItemPriceCommand, NDISSupportItemPriceResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public UpdateNDISSupportItemPriceCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        UpdateNDISSupportItemPriceCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateExistsAsync))]
    private async Task<NDISSupportItemPriceResponse> ValidateExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.NDISSupportItemPriceRepository.Query.AnyAsync(p => p.Id == _command.Id, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Support item price not found.", NDISSupportItemPriceCommandHandlerErrorCodes.NotFound);

    [CommandDataValidationMethod(2, nameof(ValidateSupportItemExistsAsync))]
    private async Task<NDISSupportItemPriceResponse> ValidateSupportItemExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.NDISSupportItemRepository.Query.AnyAsync(i => i.Id == _command.Request.NDISSupportItemId, cancellationToken)
            ? Response.Ok()
            : Response.Fail("NDISSupportItemId does not reference an existing support item.", NDISSupportItemPriceCommandHandlerErrorCodes.ValidationFailed);

    [CommandDataValidationMethod(3, nameof(ValidateJurisdictionIsFreeAsync))]
    private async Task<NDISSupportItemPriceResponse> ValidateJurisdictionIsFreeAsync(CancellationToken cancellationToken)
        => await _unitOfWork.NDISSupportItemPriceRepository.Query
                .AnyAsync(p => p.NDISSupportItemId == _command.Request.NDISSupportItemId
                    && p.Jurisdiction == _command.Request.Jurisdiction
                    && p.Id != _command.Id, cancellationToken)
            ? Response.Fail("A price already exists for this NDISSupportItemId and Jurisdiction.", NDISSupportItemPriceCommandHandlerErrorCodes.UpdateFailed)
            : Response.Ok();
}
