using CmsBlazor.BusinessCommands.BackOffice.Users.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Users.Validations.Commands;

// The user exists, and its new email isn't another user's.
public class UpdateUserCommandValidationHandler : BaseCommandHandlerDataValidation<UpdateUserCommand, UserResponse>
{
    private readonly IBackOfficeUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public UpdateUserCommandValidationHandler(
        IBackOfficeUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        UpdateUserCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateUserExistsAsync))]
    private async Task<UserResponse> ValidateUserExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.BackOfficeUserRepository.Query.AnyAsync(u => u.Id == _command.Id, cancellationToken)
            ? Response.Ok()
            : Response.Fail("User not found.", UserCommandHandlerErrorCodes.NotFound);

    [CommandDataValidationMethod(2, nameof(ValidateEmailIsFreeAsync))]
    private async Task<UserResponse> ValidateEmailIsFreeAsync(CancellationToken cancellationToken)
        => await _unitOfWork.BackOfficeUserRepository.Query
                .AnyAsync(u => u.Email == _command.Request.Email && u.Id != _command.Id && !u.IsDeleted, cancellationToken)
            ? Response.Fail("A user with this email already exists.", UserCommandHandlerErrorCodes.UpdateFailed)
            : Response.Ok();
}
