using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Validations;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.CommandHandlers;

// The lifecycle:
//   activate (Draft -> Active)  -- FUNDER ONLY: it commits their budget. Refused without rules (or a
//                                  rule without reward events), after its end, when the Credit product
//                                  isn't priced in its currency, or when the funder's budget doesn't
//                                  hold that currency (ChangeCampaignStatusCommandValidationHandler).
//   pause    (Active -> Paused) -- any admin: stopping spending is always safe.
//   resume   (Paused -> Active) -- funder only, like activate.
//   end      (Active/Paused -> Ended) -- any admin.
// Every move is a conditional update plus a status-history row, which is what the engine matches
// events against -- so nothing that happens while Paused (or before activation) ever counts.
public class ChangeCampaignStatusCommandHandler :
    CampaignCommandHandlerBase,
    IRequestHandler<ChangeCampaignStatusCommand, CampaignResponse>
{
    private readonly ILogger<ChangeCampaignStatusCommandHandler> _logger;

    public ChangeCampaignStatusCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<ChangeCampaignStatusCommandHandler> logger)
        : base(serviceProvider, unitOfWork)
    {
        _logger = logger;
    }

    public async Task<CampaignResponse> Handle(ChangeCampaignStatusCommand command, CancellationToken cancellationToken)
    {
        try
        {
            // In a status the action moves from, and -- to run -- the caller's to fund and ready:
            // ChangeCampaignStatusCommandValidationHandler checked. The move is conditional on that
            // status still holding.
            var (from, orFrom, to) = CampaignStatusTransitions.Of(command.Action);
            var moved = await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                if (!await uow.CampaignRepository.TryChangeStatusAsync(command.Id, from, orFrom, to, DateTime.UtcNow, ct))
                {
                    return false;
                }

                await uow.SaveChangesAsync(ct);
                return true;
            }, cancellationToken);
            if (!moved)
            {
                return Response.Fail("The campaign changed meanwhile -- reload it and try again.", CampaignCommandHandlerErrorCodes.ValidationFailed);
            }

            return await ToResponseAsync(CampaignItem(command.Id), cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling ChangeCampaignStatusCommand ({Action}) for {Id}", command.Action, command.Id);
            return Response.Fail("An error occurred while processing the request.", CampaignCommandHandlerErrorCodes.InternalError);
        }
    }
}
