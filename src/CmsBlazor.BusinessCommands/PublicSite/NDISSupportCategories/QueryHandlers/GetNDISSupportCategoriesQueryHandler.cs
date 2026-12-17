using CmsBlazor.BusinessCommands.PublicSite.NDISSupportCategories.QueryExtensions;
using CmsBlazor.BusinessCommands.PublicSite.NDISSupportCategories.Interfaces.Queries;
using CmsBlazor.BusinessCommands.PublicSite.NDISSupportCategories.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.NDISSupportCategories.Models.Responses;
using CmsBlazor.BusinessCommands.PublicSite.NDISSupportCategories.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.PublicSite.NDISSupportCategories.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.PublicSite.NDISSupportCategories.QueryHandlers;

public class GetNDISSupportCategoriesQueryHandler :
    BasePaginatedHandler<NDISSupportCategoryItemResult, NDISSupportCategoryPaginatedResponse>,
    IRequestHandler<GetNDISSupportCategoriesQuery, NDISSupportCategoryPaginatedResponse>
{
    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;
    private readonly ILogger<GetNDISSupportCategoriesQueryHandler> _logger;

    public GetNDISSupportCategoriesQueryHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork,
        ILogger<GetNDISSupportCategoriesQueryHandler> logger) : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<NDISSupportCategoryPaginatedResponse> Handle(GetNDISSupportCategoriesQuery query, CancellationToken cancellationToken)
    {
        var queryable = _unitOfWork.NDISSupportCategoryRepository.Query.AsNoTracking();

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
            _logger.LogError(ex, "Error occurred while handling GetNDISSupportCategoriesQuery");
            return Response.Fail("An error occurred while processing the request.", NDISSupportCategoryQueryHandlerErrorCodes.InternalError);
        }
    }
}
