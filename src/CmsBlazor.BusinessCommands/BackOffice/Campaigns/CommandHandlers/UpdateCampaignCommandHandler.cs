using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Responses;
using CmsBlazor.BusinessCommands.Extensions;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.CommandHandlers;

// A Draft changes freely (all but its code). Once Active or Paused only its name, description, end
// and limit can -- consumers qualify on its rules, currency and start (clone it to change those). An
// Ended campaign doesn't change. The redemption counter is never written here (it's the engine's
// gate); a CHECK keeps a lowered limit at or above what's already issued.
public class UpdateCampaignCommandHandler :
    CampaignCommandHandlerBase,
    IRequestHandler<UpdateCampaignCommand, CampaignResponse>
{
    private readonly ILogger<UpdateCampaignCommandHandler> _logger;

    public UpdateCampaignCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<UpdateCampaignCommandHandler> logger)
        : base(serviceProvider, unitOfWork)
    {
        _logger = logger;
    }

    public async Task<CampaignResponse> Handle(UpdateCampaignCommand command, CancellationToken cancellationToken)
    {
        // Validated before it gets here: annotations on the request, UpdateCampaignCommandValidationHandler
        // (it exists, isn't Ended, and what changes may change in its status).
        var request = command.Request;
        try
        {
            var campaign = await _unitOfWork.CampaignRepository.Query.FirstAsync(c => c.Id == command.Id, cancellationToken);

            campaign.Name = request.Name.Trim();
            campaign.Description = (request.Description ?? string.Empty).Trim();
            campaign.CurrencyCode = request.CurrencyCode.NormalizeCode();

            // Once activated the start is locked -- the stored one stays, not the one sent back.
            if (campaign.Status == CampaignStatus.Draft)
            {
                campaign.StartsAt = request.StartsAt.AsUtc();
            }

            campaign.EndsAt = request.EndsAt?.AsUtc();
            campaign.MaxRedemptions = request.MaxRedemptions;

            try
            {
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (Exception ex) when (ex.Has<DbUpdateException>())
            {
                // More redemptions were issued between the check and the save.
                return Response.Fail("More redemptions were issued meanwhile -- reload and choose a higher limit.", CampaignCommandHandlerErrorCodes.ValidationFailed);
            }

            return await ToResponseAsync(CampaignItem(campaign.Id), cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling UpdateCampaignCommand for {Id}", command.Id);
            return Response.Fail("An error occurred while processing the request.", CampaignCommandHandlerErrorCodes.InternalError);
        }
    }
}
