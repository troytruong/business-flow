using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Validations.Commands;

// RegistrationGroupNumber is unique.
public class CreateNDISRegistrationGroupCommandValidationHandler : BaseCommandHandlerDataValidation<CreateNDISRegistrationGroupCommand, NDISRegistrationGroupResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public CreateNDISRegistrationGroupCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        CreateNDISRegistrationGroupCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateNumberIsFreeAsync))]
    private async Task<NDISRegistrationGroupResponse> ValidateNumberIsFreeAsync(CancellationToken cancellationToken)
        => await _unitOfWork.NDISRegistrationGroupRepository.Query.AnyAsync(g => g.RegistrationGroupNumber == _command.Request.RegistrationGroupNumber, cancellationToken)
            ? Response.Fail("A registration group with this RegistrationGroupNumber already exists.", NDISRegistrationGroupCommandHandlerErrorCodes.CreationFailed)
            : Response.Ok();
}
