using CmsBlazor.BusinessCommands.BackOffice.Consumers.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Requests;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Consumers.CommandHandlers;

// BackOffice manages ConsumerIdentityEntity exclusively via the repository/UoW pattern, never
// UserManager<ConsumerIdentityEntity> -- so role membership is set by manipulating the Roles
// skip-navigation directly (EF handles the AspNetUserRoles join-table rows on SaveChanges) rather
// than via UserManager.AddToRoleAsync/RemoveFromRoleAsync.
public class SetConsumerRoleCommandHandler :
    BaseHandler<ConsumerItemResult, ConsumerResponse>,
    IRequestHandler<SetConsumerRoleCommand, ConsumerResponse>
{
    private readonly IConsumerUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<SetConsumerRoleCommandHandler> _logger;

    public SetConsumerRoleCommandHandler(
        IServiceProvider serviceProvider,
        IConsumerUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<SetConsumerRoleCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<ConsumerResponse> Handle(SetConsumerRoleCommand command, CancellationToken cancellationToken)
    {
        // It exists -- its validation handler checked.
        var consumer = await _unitOfWork.ConsumerRepository.Query
            .Include(u => u.Roles)
            .FirstAsync(u => u.Id == command.Id && !u.IsDeleted, cancellationToken);

        var targetRole = await _unitOfWork.ConsumerRoleRepository.Query
            .FirstAsync(r => r.Name == command.Request.Role, cancellationToken);

        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                // A consumer holds exactly one of {NDISParticipant, NDISProvider,
                // NDISSupportCoordinator} at a time -- drop whichever of those they currently have
                // (usually just one row) before adding the target, rather than only ever adding.
                foreach (var existingRole in consumer.Roles
                    .Where(r => SetConsumerRoleRequest.AssignableRoles.Contains(r.Name))
                    .ToList())
                {
                    consumer.Roles.Remove(existingRole);
                }

                if (consumer.Roles.All(r => r.Id != targetRole.Id))
                {
                    consumer.Roles.Add(targetRole);
                }

                await uow.SaveChangesAsync(ct);

                return await ToResponseAsync(consumer.ToItemResult());
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling SetConsumerRoleCommand for {ConsumerId}", command.Id);
            return Response.Fail("An error occurred while processing the request.", ConsumerCommandHandlerErrorCodes.InternalError);
        }
    }
}
