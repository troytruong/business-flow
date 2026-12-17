using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Engine;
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

// Copies any campaign -- its settings and every rule with its conditions and reward events -- into a
// new Draft with a code of its own, funded by the CALLER. How an Active campaign's rules get changed:
// clone it, edit the Draft, then end the old one.
public class CloneCampaignCommandHandler :
    CampaignCommandHandlerBase,
    IRequestHandler<CloneCampaignCommand, CampaignResponse>
{
    private readonly IIdentityContext<BackOfficeIdentityEntity> _identityContext;
    private readonly ILogger<CloneCampaignCommandHandler> _logger;

    public CloneCampaignCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        IIdentityContext<BackOfficeIdentityEntity> identityContext,
        ILogger<CloneCampaignCommandHandler> logger)
        : base(serviceProvider, unitOfWork)
    {
        _identityContext = identityContext;
        _logger = logger;
    }

    public async Task<CampaignResponse> Handle(CloneCampaignCommand command, CancellationToken cancellationToken)
    {
        // Validated before it gets here: annotations on the request, CloneCampaignCommandValidationHandler
        // (the source exists, the code is free).
        var request = command.Request;
        try
        {
            // Inside the try: CurrentUser throws when there is no HttpContext.
            var funder = _identityContext.CurrentUser;

            var source = await _unitOfWork.CampaignRepository.Query
                .AsNoTracking()
                .Include(c => c.Rules).ThenInclude(r => r.Conditions)
                .Include(c => c.Rules).ThenInclude(r => r.RewardEvents)
                .AsSplitQuery()
                .FirstAsync(c => c.Id == command.Id, cancellationToken);

            var cloneId = await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                var clone = new CampaignEntity
                {
                    Code = request.Code.NormalizeCode(),
                    Name = (request.Name ?? source.Name).Trim(),
                    Description = source.Description,
                    CurrencyCode = source.CurrencyCode,
                    FunderId = funder.Id,
                    FunderType = PartyType.BackOfficeUser,
                    FunderFullName = funder.FullName ?? string.Empty,
                    StartsAt = source.StartsAt,
                    EndsAt = source.EndsAt,
                    MaxRedemptions = source.MaxRedemptions,
                    Status = CampaignStatus.Draft
                };
                await uow.CampaignRepository.AddAsync(clone);
                await uow.CampaignStatusHistoryRepository.AddAsync(new CampaignStatusHistoryEntity
                {
                    CampaignId = clone.Id,
                    Status = CampaignStatus.Draft,
                    ChangedAt = DateTime.UtcNow
                });

                foreach (var rule in source.Rules.OrderBy(r => r.Priority))
                {
                    await uow.CampaignRuleRepository.AddWithChildrenAsync(
                        new CampaignRuleEntity { CampaignId = clone.Id, Name = rule.Name, TriggerType = rule.TriggerType, Priority = rule.Priority },
                        rule.Conditions.OrderBy(c => c.CreatedDate),
                        RewardIssuer.InIssueOrder(rule.RewardEvents));
                }

                await uow.SaveChangesAsync(ct);
                return clone.Id;
            }, cancellationToken);

            return await ToResponseAsync(CampaignItem(cloneId), cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling CloneCampaignCommand for {Id}", command.Id);
            return Response.Fail("An error occurred while processing the request.", CampaignCommandHandlerErrorCodes.InternalError);
        }
    }
}
