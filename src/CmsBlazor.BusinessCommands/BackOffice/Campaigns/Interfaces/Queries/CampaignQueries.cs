using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Requests;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Responses;
using CmsBlazor.Database.Cms.Enums;
using MediatR;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.Interfaces.Queries;

public record GetCampaignsQuery(SearchCriteriaCampaignRequest CriteriaRequest) : IRequest<CampaignPaginatedResponse>;
public record GetCampaignByIdQuery(Guid Id) : IRequest<CampaignResponse>;

// What a rule can react to and test.
public record GetCampaignCatalogueQuery : IRequest<CampaignCatalogueResponse>;

// A campaign's redemptions, newest first; status and rule narrow it.
public record GetRewardRedemptionsQuery(Guid CampaignId, RewardRedemptionStatus? Status, Guid? RuleId, int PageNumber, int PageSize)
    : IRequest<RewardRedemptionPaginatedResponse>;
