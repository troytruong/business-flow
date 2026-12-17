using CmsBlazor.BusinessCommands.BackOffice.Users.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Users.CommandHandlers;

public class DeleteUserCommandHandler :
    BaseHandler<UserItemResult, UserResponse>,
    IRequestHandler<DeleteUserCommand, UserResponse>
{
    private readonly IBackOfficeUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<DeleteUserCommandHandler> _logger;

    public DeleteUserCommandHandler(
        IServiceProvider serviceProvider,
        IBackOfficeUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<DeleteUserCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<UserResponse> Handle(DeleteUserCommand command, CancellationToken cancellationToken)
    {
        var user = await _unitOfWork.BackOfficeUserRepository.Query
            .QueryById(command.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (user == null)
        {
            return Response.Ok("User not found or already deleted.");
        }

        return await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
        {
            try
            {
                await uow.BackOfficeUserRepository.RemoveAsync(user);
                await uow.SaveChangesAsync(ct);
                return Response.Ok("User deleted successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while deleting user {UserId}.", command.Id);
                return Response.Fail("An error occurred while deleting the user.", UserCommandHandlerErrorCodes.DeletionFailed);
            }
        }, cancellationToken);
    }
}
