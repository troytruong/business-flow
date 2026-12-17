using CmsBlazor.BusinessCommands.BackOffice.Users.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Users.Validations.Queries;

// The account exists and isn't deleted.
public class GetUserByIdQueryValidationHandler : BaseCommandHandlerDataValidation<GetUserByIdQuery, UserResponse>
{
    private readonly IBackOfficeUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public GetUserByIdQueryValidationHandler(
        IBackOfficeUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        GetUserByIdQuery query)
        : base(query)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateUserExistsAsync))]
    private async Task<UserResponse> ValidateUserExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.BackOfficeUserRepository.Query.AnyAsync(u => u.Id == _command.Id && !u.IsDeleted, cancellationToken)
            ? Response.Ok()
            : Response.Fail("User not found.", UserCommandHandlerErrorCodes.NotFound);
}
