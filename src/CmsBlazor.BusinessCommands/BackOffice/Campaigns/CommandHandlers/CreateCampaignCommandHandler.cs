using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Responses;
using CmsBlazor.BusinessCommands.Extensions;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Security.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.CommandHandlers;

// A new campaign, as a Draft with no rules yet. Its FUNDER is the caller: their budget pays its
// redemptions, so only they can later activate or resume it.
public class CreateCampaignCommandHandler :
    CampaignCommandHandlerBase,
    IRequestHandler<CreateCampaignCommand, CampaignResponse>
{
    private readonly IIdentityContext<BackOfficeIdentityEntity> _identityContext;
    private readonly ILogger<CreateCampaignCommandHandler> _logger;

    public CreateCampaignCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        IIdentityContext<BackOfficeIdentityEntity> identityContext,
        ILogger<CreateCampaignCommandHandler> logger)
        : base(serviceProvider, unitOfWork)
    {
        _identityContext = identityContext;
        _logger = logger;
    }

    public async Task<CampaignResponse> Handle(CreateCampaignCommand command, CancellationToken cancellationToken)
    {
        // Validated before it gets here: annotations on the request, CreateCampaignCommandValidationHandler.
        var request = command.Request;
        try
        {
            // Inside the try: CurrentUser throws when there is no HttpContext.
            var funder = _identityContext.CurrentUser;

            var campaignId = await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                var campaign = new CampaignEntity
                {
                    Code = request.Code.NormalizeCode(),
                    Name = request.Name.Trim(),
                    Description = (request.Description ?? string.Empty).Trim(),
                    CurrencyCode = request.CurrencyCode.NormalizeCode(),
                    FunderId = funder.Id,
                    FunderType = PartyType.BackOfficeUser,
                    FunderFullName = funder.FullName ?? string.Empty,
                    StartsAt = request.StartsAt.AsUtc(),
                    EndsAt = request.EndsAt?.AsUtc(),
                    MaxRedemptions = request.MaxRedemptions,
                    Status = CampaignStatus.Draft
                };
                await uow.CampaignRepository.AddAsync(campaign);
                await uow.CampaignStatusHistoryRepository.AddAsync(new CampaignStatusHistoryEntity
                {
                    CampaignId = campaign.Id,
                    Status = CampaignStatus.Draft,
                    ChangedAt = DateTime.UtcNow
                });
                await uow.SaveChangesAsync(ct);
                return campaign.Id;
            }, cancellationToken);

            return await ToResponseAsync(CampaignItem(campaignId), cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling CreateCampaignCommand for {Code}", request.Code);
            return Response.Fail("An error occurred while processing the request.", CampaignCommandHandlerErrorCodes.InternalError);
        }
    }
}
