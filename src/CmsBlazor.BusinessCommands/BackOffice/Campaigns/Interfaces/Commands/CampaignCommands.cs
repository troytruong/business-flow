using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Requests;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Responses;
using MediatR;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.Interfaces.Commands;

// Funded by the caller.
public record CreateCampaignCommand(CreateCampaignRequest Request) : IRequest<CampaignResponse>;
public record UpdateCampaignCommand(Guid Id, UpdateCampaignRequest Request) : IRequest<CampaignResponse>;

// Drafts only -- a hard delete, rules and all.
public record DeleteCampaignCommand(Guid Id) : IRequest<CampaignResponse>;

// Rules are saved whole, on Drafts only; each answers with the whole campaign.
public record CreateCampaignRuleCommand(Guid CampaignId, SaveCampaignRuleRequest Request) : IRequest<CampaignResponse>;
public record UpdateCampaignRuleCommand(Guid CampaignId, Guid RuleId, SaveCampaignRuleRequest Request) : IRequest<CampaignResponse>;
public record DeleteCampaignRuleCommand(Guid CampaignId, Guid RuleId) : IRequest<CampaignResponse>;

public record ChangeCampaignStatusCommand(Guid Id, CampaignStatusAction Action) : IRequest<CampaignResponse>;

// Copies any campaign, rules included, into a new Draft funded by the caller.
public record CloneCampaignCommand(Guid Id, CloneCampaignRequest Request) : IRequest<CampaignResponse>;

// Only while it's still Pending.
public record CancelRewardRedemptionCommand(Guid CampaignId, Guid RedemptionId) : IRequest<RewardRedemptionResponse>;

// "Process now": close expired campaigns, discover, evaluate and pay out once.
public record RunCampaignsCommand : IRequest<CampaignRunResponse>;
