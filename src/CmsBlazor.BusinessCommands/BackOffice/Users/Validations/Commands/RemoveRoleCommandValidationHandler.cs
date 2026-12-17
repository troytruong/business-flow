using CmsBlazor.BusinessCommands.BackOffice.Users.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Users.Validations.Commands;

// The user exists (a role it doesn't hold is the handler's "nothing to do").
public class RemoveRoleCommandValidationHandler : BaseCommandHandlerDataValidation<RemoveRoleCommand, UserResponse>
{
    private readonly IBackOfficeUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public RemoveRoleCommandValidationHandler(
        IBackOfficeUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        RemoveRoleCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateUserExistsAsync))]
    private async Task<UserResponse> ValidateUserExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.BackOfficeUserRepository.Query.AnyAsync(u => u.Id == _command.UserId && !u.IsDeleted, cancellationToken)
            ? Response.Ok()
            : Response.Fail("User not found.", UserCommandHandlerErrorCodes.NotFound);
}
