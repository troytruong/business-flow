using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Security.Interfaces;
using CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.CampaignRule;

namespace CmsBlazor.DataExecutionQueries.Repositories.BackOffices;
public sealed class CampaignRuleRepository :
BaseRepository<CampaignRuleEntity, CampaignRuleExecution, BackOfficeIdentityEntity>,
ICampaignRuleRepository<BackOfficeIdentityEntity>
{
    public CampaignRuleRepository(
        IServiceProvider serviceProvider,
        IIdentityContext<BackOfficeIdentityEntity> userIdentityContext,
        CmsDbContext dbContext
        )
        : base(serviceProvider, userIdentityContext, dbContext)
    {
    }

    // Adds the rule, then its conditions and reward events (already validated and normalised) copied
    // onto it; the caller saves, inside its own transaction.
    public async Task AddWithChildrenAsync(
        CampaignRuleEntity rule,
        IEnumerable<CampaignRuleConditionEntity> conditions,
        IEnumerable<CampaignRewardEventEntity> rewardEvents)
    {
        await AddAsync(rule);
        await AddChildrenAsync(rule.Id, conditions, rewardEvents);
    }

    // Adds conditions and reward events copied onto an existing rule -- copies, never the instances
    // given (a clone passes its source campaign's rows); the caller saves.
    public async Task AddChildrenAsync(
        Guid ruleId,
        IEnumerable<CampaignRuleConditionEntity> conditions,
        IEnumerable<CampaignRewardEventEntity> rewardEvents)
    {
        foreach (var condition in conditions)
        {
            await _dataExecution.AddRelatedAsync(new CampaignRuleConditionEntity
            {
                RuleId = ruleId,
                Field = condition.Field,
                Operator = condition.Operator,
                Value = condition.Value
            });
        }

        foreach (var rewardEvent in rewardEvents)
        {
            await _dataExecution.AddRelatedAsync(new CampaignRewardEventEntity
            {
                RuleId = ruleId,
                Name = rewardEvent.Name,
                RewardType = rewardEvent.RewardType,
                Points = rewardEvent.Points,
                OncePerConsumer = rewardEvent.OncePerConsumer
            });
        }
    }
}
