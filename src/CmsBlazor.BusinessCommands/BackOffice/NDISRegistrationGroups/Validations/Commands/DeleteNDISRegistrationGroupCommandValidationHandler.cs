using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Validations.Commands;

// It exists, and no support item still refers to it.
public class DeleteNDISRegistrationGroupCommandValidationHandler : BaseCommandHandlerDataValidation<DeleteNDISRegistrationGroupCommand, NDISRegistrationGroupResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public DeleteNDISRegistrationGroupCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        DeleteNDISRegistrationGroupCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateExistsAsync))]
    private async Task<NDISRegistrationGroupResponse> ValidateExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.NDISRegistrationGroupRepository.Query.AnyAsync(e => e.Id == _command.Id, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Registration group not found.", NDISRegistrationGroupCommandHandlerErrorCodes.NotFound);

    [CommandDataValidationMethod(2, nameof(ValidateNotInUseAsync))]
    private async Task<NDISRegistrationGroupResponse> ValidateNotInUseAsync(CancellationToken cancellationToken)
        => await _unitOfWork.NDISSupportItemRepository.Query.AnyAsync(i => i.NDISRegistrationGroupId == _command.Id, cancellationToken)
            ? Response.Fail("This registration group is referenced by one or more support items and cannot be deleted.", NDISRegistrationGroupCommandHandlerErrorCodes.DeletionFailed)
            : Response.Ok();
}
