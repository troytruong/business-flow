namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.Engine;

// A Pending redemption the engine is about to pay: what its trigger checks first
// (ICampaignTrigger.CheckPayoutsAsync) and what the Reward transaction is built from. SourceId is the
// trigger event's -- what the consumer did.
public sealed record PendingRewardPayout(
    Guid Id,
    Guid CampaignId,
    Guid TriggerEventId,
    Guid SourceId,
    Guid ConsumerId,
    string ConsumerFullName,
    decimal Points,
    string CampaignName,
    string CurrencyCode,
    Guid FunderId,
    string FunderFullName,
    string RewardEventName,
    DateTime IssuedAt);
