using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Responses;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.CommandHandlers;

// A Draft only -- hard-deleted with its rules, conditions, reward events and history (cascades).
// Anything that has been Active is history, like a transaction: end it instead.
public class DeleteCampaignCommandHandler :
    CampaignCommandHandlerBase,
    IRequestHandler<DeleteCampaignCommand, CampaignResponse>
{
    private readonly ILogger<DeleteCampaignCommandHandler> _logger;

    public DeleteCampaignCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<DeleteCampaignCommandHandler> logger)
        : base(serviceProvider, unitOfWork)
    {
        _logger = logger;
    }

    public async Task<CampaignResponse> Handle(DeleteCampaignCommand command, CancellationToken cancellationToken)
    {
        try
        {
            // It exists and is a Draft -- DeleteCampaignCommandValidationHandler checked. Read before
            // it goes: the answer is the campaign as it was.
            var deleted = await CampaignItem(command.Id).FirstAsync(cancellationToken);

            // Conditional on still being a Draft, so an activation in the meantime can't be deleted.
            var removed = await _unitOfWork.CampaignRepository.Query
                .Where(c => c.Id == command.Id && c.Status == CampaignStatus.Draft)
                .ExecuteDeleteAsync(cancellationToken);
            if (removed == 0)
            {
                return Response.Fail("The campaign was activated meanwhile -- end it instead.", CampaignCommandHandlerErrorCodes.ValidationFailed);
            }

            return await ToResponseAsync(deleted);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling DeleteCampaignCommand for {Id}", command.Id);
            return Response.Fail("An error occurred while processing the request.", CampaignCommandHandlerErrorCodes.InternalError);
        }
    }
}
