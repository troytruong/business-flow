using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Engine;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Responses.DTOs;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.Cms.Enums;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.QueryExtensions;

public static class CampaignQueryExtensions
{
    // The currencies a campaign can pay in: active and REAL -- a budget never holds credits.
    public static IQueryable<CurrencyEntity> PayingCampaigns(this IQueryable<CurrencyEntity> currencies, string currencyCode)
        => currencies.Where(c => c.Code == currencyCode && c.IsActive && !c.IsInternal);

    // Campaigns as the API returns them: rules by priority, each with its conditions and reward
    // events (in issue order -- RewardIssuer.InIssueOrder), and totals: redemptions by status, what
    // the Granted ones cost, and whether the funder's available budget covers what's still owed at
    // the Credit product's current price in the campaign's currency -- `creditPrices` is what's on
    // sale of it (CatalogueExtensions.OnSale on the variant-price repository).
    // One projection, split into a few queries -- a list costs the same few round trips as one.
    public static IQueryable<CampaignItemResult> ToItemResultQueryable(
        this IQueryable<CampaignEntity> campaigns,
        IQueryable<RewardRedemptionEntity> redemptions,
        IQueryable<BudgetEntity> budgets,
        IQueryable<VariantPriceEntity> creditPrices)
        => campaigns
            .Select(c => new
            {
                Campaign = c,
                Pending = redemptions.Count(r => r.CampaignId == c.Id && r.Status == RewardRedemptionStatus.Pending),
                Granted = redemptions.Count(r => r.CampaignId == c.Id && r.Status == RewardRedemptionStatus.Granted),
                Declined = redemptions.Count(r => r.CampaignId == c.Id && r.Status == RewardRedemptionStatus.Declined),
                Cancelled = redemptions.Count(r => r.CampaignId == c.Id && r.Status == RewardRedemptionStatus.Cancelled),
                PendingPoints = redemptions.Where(r => r.CampaignId == c.Id && r.Status == RewardRedemptionStatus.Pending).Sum(r => r.Points),
                GrantedPoints = redemptions.Where(r => r.CampaignId == c.Id && r.Status == RewardRedemptionStatus.Granted).Sum(r => r.Points),
                AmountSpent = redemptions.Where(r => r.CampaignId == c.Id && r.Status == RewardRedemptionStatus.Granted).Sum(r => r.Transaction.Amount),
                CreditPrice = creditPrices
                    .Where(p => p.Currency.Code == c.CurrencyCode && !p.Currency.IsInternal)
                    .Select(p => (decimal?)p.Amount)
                    .FirstOrDefault(),
                FunderAvailable = budgets
                    .Where(b => b.OwnerId == c.FunderId && b.OwnerType == PartyType.BackOfficeUser && b.CurrencyCode == c.CurrencyCode)
                    .Select(b => b.Balance - b.Reserved)
                    .FirstOrDefault()
            })
            .Select(x => new CampaignItemResult
            {
                Id = x.Campaign.Id,
                Code = x.Campaign.Code,
                Name = x.Campaign.Name,
                Description = x.Campaign.Description,
                CurrencyCode = x.Campaign.CurrencyCode,
                FunderId = x.Campaign.FunderId,
                FunderFullName = x.Campaign.FunderFullName,
                StartsAt = x.Campaign.StartsAt,
                EndsAt = x.Campaign.EndsAt,
                MaxRedemptions = x.Campaign.MaxRedemptions,
                IssuedRedemptions = x.Campaign.IssuedRedemptions,
                Status = x.Campaign.Status,
                CreatedDate = x.Campaign.CreatedDate,
                ModifiedDate = x.Campaign.ModifiedDate,
                Rules = x.Campaign.Rules
                    .OrderBy(r => r.Priority)
                    .Select(r => new CampaignRuleItemResult
                    {
                        Id = r.Id,
                        Name = r.Name,
                        TriggerType = r.TriggerType,
                        Priority = r.Priority,
                        Conditions = r.Conditions
                            .OrderBy(k => k.CreatedDate)
                            .Select(k => new CampaignRuleConditionItemResult
                            {
                                Id = k.Id,
                                Field = k.Field,
                                Operator = k.Operator,
                                Values = CampaignConditionCatalogue.Deserialize(k.Value)
                            })
                            .ToList(),
                        RewardEvents = r.RewardEvents
                            .OrderBy(e => e.CreatedDate)
                            .ThenBy(e => e.Name)
                            .Select(e => new CampaignRewardEventItemResult
                            {
                                Id = e.Id,
                                Name = e.Name,
                                RewardType = e.RewardType,
                                Points = e.Points,
                                OncePerConsumer = e.OncePerConsumer
                            })
                            .ToList()
                    })
                    .ToList(),
                Totals = new CampaignTotalsItemResult
                {
                    Pending = x.Pending,
                    Granted = x.Granted,
                    Declined = x.Declined,
                    Cancelled = x.Cancelled,
                    PendingPoints = x.PendingPoints,
                    GrantedPoints = x.GrantedPoints,
                    AmountSpent = x.AmountSpent,
                    CreditPrice = x.CreditPrice,
                    PendingCost = x.CreditPrice * x.PendingPoints,
                    FunderAvailable = x.FunderAvailable,
                    LowBudget = x.PendingPoints > 0 && (x.CreditPrice == null || x.CreditPrice * x.PendingPoints > x.FunderAvailable)
                }
            })
            .AsSplitQuery();

    public static IQueryable<RewardRedemptionItemResult> ToItemResultQueryable(this IQueryable<RewardRedemptionEntity> redemptions)
        => redemptions.Select(r => new RewardRedemptionItemResult
        {
            Id = r.Id,
            CampaignId = r.CampaignId,
            RuleId = r.RuleId,
            RuleName = r.Rule.Name,
            RewardEventId = r.RewardEventId,
            RewardEventName = r.RewardEvent.Name,
            TriggerEventId = r.TriggerEventId,
            TriggerType = r.TriggerEvent.TriggerType,
            OccurredAt = r.TriggerEvent.OccurredAt,
            ConsumerId = r.ConsumerId,
            ConsumerEmail = r.ConsumerEmail,
            ConsumerFullName = r.ConsumerFullName,
            Points = r.Points,
            Status = r.Status,
            DeclineReason = r.DeclineReason,
            IssuedAt = r.IssuedAt,
            TransactionId = r.TransactionId,
            GrantedAt = r.GrantedAt,
            CreatedDate = r.CreatedDate,
            ModifiedDate = r.ModifiedDate
        });
}
