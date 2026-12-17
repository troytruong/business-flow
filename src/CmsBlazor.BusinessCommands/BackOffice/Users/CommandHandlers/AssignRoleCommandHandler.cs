using CmsBlazor.BusinessCommands.BackOffice.Users.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Users.CommandHandlers;

public class AssignRoleCommandHandler :
    BaseHandler<UserItemResult, UserResponse>,
    IRequestHandler<AssignRoleCommand, UserResponse>
{
    private readonly IBackOfficeUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<AssignRoleCommandHandler> _logger;

    public AssignRoleCommandHandler(
        IServiceProvider serviceProvider,
        IBackOfficeUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<AssignRoleCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<UserResponse> Handle(AssignRoleCommand command, CancellationToken cancellationToken)
    {
        // Both exist -- AssignRoleCommandValidationHandler checked.
        var user = await _unitOfWork.BackOfficeUserRepository.Query
            .Include(u => u.Roles)
            .FirstAsync(u => u.Id == command.UserId, cancellationToken);
        var role = await _unitOfWork.BackOfficeRoleRepository.Query
            .FirstAsync(r => r.NormalizedName == command.Request.Role.ToUpperInvariant(), cancellationToken);

        var alreadyAssigned = user.Roles.Any(r => r.Id == role.Id);
        if (alreadyAssigned)
        {
            return Response.Ok("User is already assigned to this role.");
        }

        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                user.Roles.Add(role);
                await uow.SaveChangesAsync(ct);

                return await ToResponseAsync(user.ToItemResult());
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error assigning role {Role} to user {UserId}", command.Request.Role, command.UserId);
            return Response.Fail("An error occurred while assigning the role.", UserCommandHandlerErrorCodes.InternalError);
        }
    }
}
