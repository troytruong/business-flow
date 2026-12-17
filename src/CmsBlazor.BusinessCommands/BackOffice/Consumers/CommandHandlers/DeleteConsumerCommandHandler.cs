using CmsBlazor.BusinessCommands.BackOffice.Consumers.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Consumers.CommandHandlers;

public class DeleteConsumerCommandHandler :
    BaseHandler<ConsumerItemResult, ConsumerResponse>,
    IRequestHandler<DeleteConsumerCommand, ConsumerResponse>
{
    private readonly IConsumerUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<DeleteConsumerCommandHandler> _logger;

    public DeleteConsumerCommandHandler(
        IServiceProvider serviceProvider,
        IConsumerUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<DeleteConsumerCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<ConsumerResponse> Handle(DeleteConsumerCommand command, CancellationToken cancellationToken)
    {
        var consumer = await _unitOfWork.ConsumerRepository.Query
            .QueryById(command.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (consumer == null || consumer.IsDeleted)
        {
            return Response.Ok("Consumer not found or already deleted.");
        }

        return await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
        {
            try
            {
                await uow.ConsumerRepository.RemoveAsync(consumer);
                await uow.SaveChangesAsync(ct);
                return Response.Ok("Consumer deleted successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while deleting consumer {ConsumerId}.", command.Id);
                return Response.Fail("An error occurred while deleting the consumer.", ConsumerCommandHandlerErrorCodes.DeletionFailed);
            }
        }, cancellationToken);
    }
}
