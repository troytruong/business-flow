using CmsBlazor.BusinessCommands.BackOffice.Users.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Users.CommandHandlers;

public class RemoveRoleCommandHandler :
    BaseHandler<UserItemResult, UserResponse>,
    IRequestHandler<RemoveRoleCommand, UserResponse>
{
    private readonly IBackOfficeUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<RemoveRoleCommandHandler> _logger;

    public RemoveRoleCommandHandler(
        IServiceProvider serviceProvider,
        IBackOfficeUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<RemoveRoleCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<UserResponse> Handle(RemoveRoleCommand command, CancellationToken cancellationToken)
    {
        // It exists -- RemoveRoleCommandValidationHandler checked.
        var user = await _unitOfWork.BackOfficeUserRepository.Query
            .Include(u => u.Roles)
            .FirstAsync(u => u.Id == command.UserId && !u.IsDeleted, cancellationToken);

        var role = await _unitOfWork.BackOfficeRoleRepository.Query
            .FirstOrDefaultAsync(r => r.NormalizedName == command.Role.ToUpperInvariant(), cancellationToken);
        if (role == null)
        {
            return Response.Ok("User is not assigned to this role.");
        }

        var userRole = user.Roles.FirstOrDefault(r => r.Id == role.Id);
        if (userRole == null)
        {
            return Response.Ok("User is not assigned to this role.");
        }

        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                user.Roles.Remove(userRole);
                await uow.SaveChangesAsync(ct);
                return await ToResponseAsync(user.ToItemResult());
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error removing role {Role} from user {UserId}", command.Role, command.UserId);
            return Response.Fail("An error occurred while removing the role.", UserCommandHandlerErrorCodes.InternalError);
        }
    }
}
