using CmsBlazor.BusinessCommands.PublicSite.ConsumerProfile.Interfaces.Commands;
using CmsBlazor.BusinessCommands.PublicSite.ConsumerProfile.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.ConsumerProfile.Models.Responses;
using CmsBlazor.BusinessCommands.PublicSite.ConsumerProfile.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.PublicSite.ConsumerProfile.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Security.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.PublicSite.ConsumerProfile.CommandHandlers;

public class UpdateMyConsumerProfileCommandHandler :
    BaseHandler<ConsumerProfileItemResult, ConsumerProfileResponse>,
    IRequestHandler<UpdateMyConsumerProfileCommand, ConsumerProfileResponse>
{
    private readonly IConsumerUnitOfWork<ConsumerIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<ConsumerIdentityEntity> _identityContext;
    private readonly ILogger<UpdateMyConsumerProfileCommandHandler> _logger;

    public UpdateMyConsumerProfileCommandHandler(
        IServiceProvider serviceProvider,
        IConsumerUnitOfWork<ConsumerIdentityEntity> unitOfWork,
        IIdentityContext<ConsumerIdentityEntity> identityContext,
        ILogger<UpdateMyConsumerProfileCommandHandler> logger) : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _identityContext = identityContext;
        _logger = logger;
    }

    public async Task<ConsumerProfileResponse> Handle(UpdateMyConsumerProfileCommand command, CancellationToken cancellationToken)
    {
        // Validated before it gets here: annotations on the request, UpdateMyConsumerProfileCommandValidationHandler.
        var consumerId = _identityContext.CurrentUser.Id;

        // Tracked load (not the identityContext.CurrentUser instance above) -- same "materializing
        // before mutation needs its own query" rule as SetConsumerRoleCommandHandler, rather than
        // relying on IIdentityContext's UserManager-resolved instance sharing this handler's
        // DbContext.
        var consumer = await _unitOfWork.ConsumerRepository.Query.FirstAsync(c => c.Id == consumerId, cancellationToken);

        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                consumer.FullName = command.Request.FullName.Trim();
                await uow.SaveChangesAsync(ct);
                return await ToResponseAsync(consumer.ToItemResult());
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling UpdateMyConsumerProfileCommand for consumer {ConsumerId}", consumerId);
            return Response.Fail("An error occurred while processing the request.", ConsumerProfileCommandHandlerErrorCodes.InternalError);
        }
    }
}
