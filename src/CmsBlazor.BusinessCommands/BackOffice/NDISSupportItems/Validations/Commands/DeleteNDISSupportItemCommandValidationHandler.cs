using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Validations.Commands;

// It exists.
public class DeleteNDISSupportItemCommandValidationHandler : BaseCommandHandlerDataValidation<DeleteNDISSupportItemCommand, NDISSupportItemResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public DeleteNDISSupportItemCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        DeleteNDISSupportItemCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateExistsAsync))]
    private async Task<NDISSupportItemResponse> ValidateExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.NDISSupportItemRepository.Query.AnyAsync(i => i.Id == _command.Id, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Support item not found.", NDISSupportItemCommandHandlerErrorCodes.NotFound);
}
