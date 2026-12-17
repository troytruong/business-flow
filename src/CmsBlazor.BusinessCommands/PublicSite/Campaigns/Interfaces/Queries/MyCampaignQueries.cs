using CmsBlazor.BusinessCommands.PublicSite.Campaigns.Models.Requests;
using CmsBlazor.BusinessCommands.PublicSite.Campaigns.Models.Responses;
using MediatR;

namespace CmsBlazor.BusinessCommands.PublicSite.Campaigns.Interfaces.Queries;

// The CALLER's own rewards, newest first -- never anybody else's.
public record GetMyRewardRedemptionsQuery(SearchCriteriaMyRewardRedemptionRequest CriteriaRequest) : IRequest<MyRewardRedemptionPaginatedResponse>;
