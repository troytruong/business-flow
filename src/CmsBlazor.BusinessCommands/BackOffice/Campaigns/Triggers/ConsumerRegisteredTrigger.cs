using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.Triggers;

// "A consumer registers": every new consumer account in cms_consumer -- every consumer is a
// PublicSite consumer, whether they registered themselves or an admin created the account.
// Discovered by CreatedDate, because accounts are created in another database (Identity.WebApi
// writes them, outside any cms_blazor transaction). Offers only the shared consumer facts.
public sealed class ConsumerRegisteredTrigger : DiscoveredCampaignTriggerBase
{
    public static CampaignTriggerDefinition TriggerDefinition { get; } = new(
        CampaignTriggerType.ConsumerRegistered,
        "A consumer registers",
        [CampaignConditionField.ConsumerRole, CampaignConditionField.EmailDomain, CampaignConditionField.OccurredAt]);

    public ConsumerRegisteredTrigger(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        IConsumerUnitOfWork<BackOfficeIdentityEntity> consumerUnitOfWork,
        ILogger<ConsumerRegisteredTrigger> logger)
        : base(unitOfWork, consumerUnitOfWork, logger)
    {
    }

    public override CampaignTriggerDefinition Definition => TriggerDefinition;

    protected override async Task<IReadOnlyList<CampaignTriggerSource>> ReadSourcesAsync(
        DateTime from,
        DateTime to,
        int take,
        CancellationToken cancellationToken)
        => await ConsumerUnitOfWork.ConsumerRepository.Query
            .AsNoTracking()
            .Where(c => c.CreatedDate >= from && c.CreatedDate <= to)
            .OrderBy(c => c.CreatedDate)
            .Take(take)
            .Select(c => new CampaignTriggerSource(CampaignTriggerSourceType.Consumer, c.Id, c.Id, c.Email, c.FullName, c.CreatedDate))
            .ToListAsync(cancellationToken);
}
