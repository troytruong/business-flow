using CmsBlazor.BusinessCommands.BackOffice.Users.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Users.Validations.Commands;

// A new user's email is free, and every role it asks for exists.
public class CreateUserCommandValidationHandler : BaseCommandHandlerDataValidation<CreateUserCommand, UserResponse>
{
    private readonly IBackOfficeUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public CreateUserCommandValidationHandler(
        IBackOfficeUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        CreateUserCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateEmailIsFreeAsync))]
    private async Task<UserResponse> ValidateEmailIsFreeAsync(CancellationToken cancellationToken)
        => await _unitOfWork.BackOfficeUserRepository.Query.AnyAsync(u => u.Email == _command.Request.Email && !u.IsDeleted, cancellationToken)
            ? Response.Fail("A user with this email already exists.", UserCommandHandlerErrorCodes.CreationFailed)
            : Response.Ok();

    // NormalizedName is always upper-case (ASP.NET Core Identity convention); requests send natural-cased
    // names ("Editor"), so they are normalised before comparing.
    [CommandDataValidationMethod(2, nameof(ValidateRolesExistAsync))]
    private async Task<UserResponse> ValidateRolesExistAsync(CancellationToken cancellationToken)
    {
        var requested = (_command.Request.Roles ?? []).Select(r => r.ToUpperInvariant()).ToList();
        if (requested.Count == 0)
        {
            return Response.Ok();
        }

        var known = await _unitOfWork.BackOfficeRoleRepository.Query
            .Where(r => requested.Contains(r.NormalizedName))
            .Select(r => r.NormalizedName)
            .ToListAsync(cancellationToken);
        var missing = requested.Except(known).ToList();
        return missing.Count == 0
            ? Response.Ok()
            : Response.Fail($"Roles not found: {string.Join(", ", missing)}", UserCommandHandlerErrorCodes.RoleAssignmentFailed);
    }
}
