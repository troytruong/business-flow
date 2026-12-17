using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Validations.Commands;

// It exists, and its new RegistrationGroupNumber isn't another's.
public class UpdateNDISRegistrationGroupCommandValidationHandler : BaseCommandHandlerDataValidation<UpdateNDISRegistrationGroupCommand, NDISRegistrationGroupResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public UpdateNDISRegistrationGroupCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        UpdateNDISRegistrationGroupCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateExistsAsync))]
    private async Task<NDISRegistrationGroupResponse> ValidateExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.NDISRegistrationGroupRepository.Query.AnyAsync(e => e.Id == _command.Id, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Registration group not found.", NDISRegistrationGroupCommandHandlerErrorCodes.NotFound);

    [CommandDataValidationMethod(2, nameof(ValidateNumberIsFreeAsync))]
    private async Task<NDISRegistrationGroupResponse> ValidateNumberIsFreeAsync(CancellationToken cancellationToken)
        => await _unitOfWork.NDISRegistrationGroupRepository.Query
                .AnyAsync(g => g.RegistrationGroupNumber == _command.Request.RegistrationGroupNumber && g.Id != _command.Id, cancellationToken)
            ? Response.Fail("A registration group with this RegistrationGroupNumber already exists.", NDISRegistrationGroupCommandHandlerErrorCodes.UpdateFailed)
            : Response.Ok();
}
