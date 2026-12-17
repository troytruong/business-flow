using CmsBlazor.BusinessCommands.BackOffice.Consumers.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Security.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Consumers.CommandHandlers;

public class UpdateConsumerCommandHandler :
    BaseHandler<ConsumerItemResult, ConsumerResponse>,
    IRequestHandler<UpdateConsumerCommand, ConsumerResponse>
{
    private readonly IConsumerUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<BackOfficeIdentityEntity> _userIdentityContext;
    private readonly ILogger<UpdateConsumerCommandHandler> _logger;

    public UpdateConsumerCommandHandler(
        IServiceProvider serviceProvider,
        IConsumerUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        IIdentityContext<BackOfficeIdentityEntity> userIdentityContext,
        ILogger<UpdateConsumerCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _userIdentityContext = userIdentityContext;
        _logger = logger;
    }

    public async Task<ConsumerResponse> Handle(UpdateConsumerCommand command, CancellationToken cancellationToken)
    {
        // It exists -- its validation handler checked.
        var consumer = await _unitOfWork.ConsumerRepository.Query
            .Include(u => u.Roles)
            .FirstAsync(u => u.Id == command.Id && !u.IsDeleted, cancellationToken);

        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                consumer.FullName = command.Request.FullName;
                consumer.Email = command.Request.Email;
                consumer.NormalizedEmail = command.Request.Email.ToUpperInvariant();

                await uow.SaveChangesAsync(ct);
                return await ToResponseAsync(consumer.ToItemResult());
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling UpdateConsumerCommand for {ConsumerId}", command.Id);
            return Response.Fail("An error occurred while processing the request.", ConsumerCommandHandlerErrorCodes.InternalError);
        }
    }
}
