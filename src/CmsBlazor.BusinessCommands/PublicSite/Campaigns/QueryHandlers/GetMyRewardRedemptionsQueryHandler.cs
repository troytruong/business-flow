using CmsBlazor.BusinessCommands.PublicSite.Campaigns.Interfaces.Queries;
using CmsBlazor.BusinessCommands.PublicSite.Campaigns.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.Campaigns.Models.Responses;
using CmsBlazor.BusinessCommands.PublicSite.Campaigns.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.PublicSite.Campaigns.QueryExtensions;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Security.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.PublicSite.Campaigns.QueryHandlers;

// The caller's own campaign rewards that are on their way (Pending) or have landed (Granted) -- what
// the dashboard shows. Declined and cancelled ones are admin bookkeeping and aren't shown.
public class GetMyRewardRedemptionsQueryHandler :
    BasePaginatedHandler<MyRewardRedemptionItemResult, MyRewardRedemptionPaginatedResponse>,
    IRequestHandler<GetMyRewardRedemptionsQuery, MyRewardRedemptionPaginatedResponse>
{
    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<ConsumerIdentityEntity> _identityContext;
    private readonly ILogger<GetMyRewardRedemptionsQueryHandler> _logger;

    public GetMyRewardRedemptionsQueryHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork,
        IIdentityContext<ConsumerIdentityEntity> identityContext,
        ILogger<GetMyRewardRedemptionsQueryHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _identityContext = identityContext;
        _logger = logger;
    }

    public async Task<MyRewardRedemptionPaginatedResponse> Handle(GetMyRewardRedemptionsQuery query, CancellationToken cancellationToken)
    {
        var criteria = query.CriteriaRequest;
        try
        {
            // Inside the try: CurrentUser throws when there is no HttpContext.
            var consumerId = _identityContext.CurrentUser.Id;

            // Only what the consumer is getting or got -- a declined or cancelled reward isn't theirs to see.
            var queryable = _unitOfWork.RewardRedemptionRepository.Query
                .AsNoTracking()
                .Where(r => r.ConsumerId == consumerId
                    && (r.Status == RewardRedemptionStatus.Pending || r.Status == RewardRedemptionStatus.Granted));
            var totalCount = await queryable.CountAsync(cancellationToken);
            queryable = queryable.BuildQueryWithSearchCriteria(criteria);
            var totalFilteredCount = await queryable.CountAsync(cancellationToken);
            var page = queryable
                .ApplyOrderBy(criteria.GetSortFieldInfoBy(criteria.SortByField), criteria.SortDirection)
                .QueryByPaging(offset: (criteria.PageNumber - 1) * criteria.PageSize, limit: criteria.PageSize);
            var items = await page
                .Select(r => new MyRewardRedemptionItemResult
                {
                    Id = r.Id,
                    CampaignName = r.Campaign.Name,
                    RewardName = r.RewardEvent.Name,
                    Points = r.Points,
                    Status = r.Status,
                    IssuedAt = r.IssuedAt,
                    GrantedAt = r.GrantedAt,
                    CreatedDate = r.CreatedDate,
                    ModifiedDate = r.ModifiedDate
                })
                .ToListAsync(cancellationToken);
            return await ToResponseAsync(items, totalCount, totalFilteredCount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling GetMyRewardRedemptionsQuery");
            return Response.Fail("An error occurred while processing the request.", MyCampaignQueryHandlerErrorCodes.InternalError);
        }
    }
}
