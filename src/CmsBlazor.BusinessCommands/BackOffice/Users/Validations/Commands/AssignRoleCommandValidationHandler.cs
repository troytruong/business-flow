using CmsBlazor.BusinessCommands.BackOffice.Users.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Users.Validations.Commands;

// The user and the role both exist.
public class AssignRoleCommandValidationHandler : BaseCommandHandlerDataValidation<AssignRoleCommand, UserResponse>
{
    private readonly IBackOfficeUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public AssignRoleCommandValidationHandler(
        IBackOfficeUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        AssignRoleCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateUserExistsAsync))]
    private async Task<UserResponse> ValidateUserExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.BackOfficeUserRepository.Query.AnyAsync(u => u.Id == _command.UserId, cancellationToken)
            ? Response.Ok()
            : Response.Fail("User not found.", UserCommandHandlerErrorCodes.NotFound);

    [CommandDataValidationMethod(2, nameof(ValidateRoleExistsAsync))]
    private async Task<UserResponse> ValidateRoleExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.BackOfficeRoleRepository.Query
                .AnyAsync(r => r.NormalizedName == _command.Request.Role.ToUpperInvariant(), cancellationToken)
            ? Response.Ok()
            : Response.Fail($"Role '{_command.Request.Role}' does not exist.", UserCommandHandlerErrorCodes.RoleNotFound);
}
