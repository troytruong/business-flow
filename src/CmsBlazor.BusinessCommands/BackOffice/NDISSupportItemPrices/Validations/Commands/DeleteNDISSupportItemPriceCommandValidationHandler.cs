using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Validations.Commands;

// It exists.
public class DeleteNDISSupportItemPriceCommandValidationHandler : BaseCommandHandlerDataValidation<DeleteNDISSupportItemPriceCommand, NDISSupportItemPriceResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public DeleteNDISSupportItemPriceCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        DeleteNDISSupportItemPriceCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateExistsAsync))]
    private async Task<NDISSupportItemPriceResponse> ValidateExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.NDISSupportItemPriceRepository.Query.AnyAsync(p => p.Id == _command.Id, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Support item price not found.", NDISSupportItemPriceCommandHandlerErrorCodes.NotFound);
}
