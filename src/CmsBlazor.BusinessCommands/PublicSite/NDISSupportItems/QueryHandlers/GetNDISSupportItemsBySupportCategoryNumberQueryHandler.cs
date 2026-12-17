using CmsBlazor.BusinessCommands.PublicSite.NDISSupportItems.QueryExtensions;
using CmsBlazor.BusinessCommands.PublicSite.NDISSupportItems.Interfaces.Queries;
using CmsBlazor.BusinessCommands.PublicSite.NDISSupportItems.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.NDISSupportItems.Models.Responses;
using CmsBlazor.BusinessCommands.PublicSite.NDISSupportItems.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.PublicSite.NDISSupportItems.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.PublicSite.NDISSupportItems.QueryHandlers;

public class GetNDISSupportItemsBySupportCategoryNumberQueryHandler :
    BasePaginatedHandler<NDISSupportItemItemResult, NDISSupportItemPaginatedResponse>,
    IRequestHandler<GetNDISSupportItemsBySupportCategoryNumberQuery, NDISSupportItemPaginatedResponse>
{
    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;
    private readonly ILogger<GetNDISSupportItemsBySupportCategoryNumberQueryHandler> _logger;

    public GetNDISSupportItemsBySupportCategoryNumberQueryHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork,
        ILogger<GetNDISSupportItemsBySupportCategoryNumberQueryHandler> logger) : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<NDISSupportItemPaginatedResponse> Handle(GetNDISSupportItemsBySupportCategoryNumberQuery query, CancellationToken cancellationToken)
    {
        var queryable = _unitOfWork.NDISSupportItemRepository.Query
            .AsNoTracking()
            .QueryBySupportCategoryNumber(query.SupportCategoryNumber);

        try
        {
            var totalCount = await queryable.CountAsync(cancellationToken);

            queryable = queryable.BuildQueryWithSearchCriteria(query.CriteriaRequest);
            var totalFilteredCount = await queryable.CountAsync(cancellationToken);

            queryable = queryable.ApplyOrderBy(
                query.CriteriaRequest.GetSortFieldInfoBy(query.CriteriaRequest.SortByField),
                query.CriteriaRequest.SortDirection);

            queryable = queryable.QueryByPaging(
                offset: (query.CriteriaRequest.PageNumber - 1) * query.CriteriaRequest.PageSize,
                limit: query.CriteriaRequest.PageSize);

            var items = await queryable.ToItemResultQueryable()
                                       .ToListAsync(cancellationToken);
            return await ToResponseAsync(items, totalCount, totalFilteredCount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling GetNDISSupportItemsBySupportCategoryNumberQuery for category {SupportCategoryNumber}", query.SupportCategoryNumber);
            return Response.Fail("An error occurred while processing the request.", NDISSupportItemQueryHandlerErrorCodes.InternalError);
        }
    }
}
