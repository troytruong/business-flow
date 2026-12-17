using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.QueryExtensions;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.QueryHandlers;

public class GetNDISSupportItemsQueryHandler :
    BasePaginatedHandler<NDISSupportItemItemResult, NDISSupportItemPaginatedResponse>,
    IRequestHandler<GetNDISSupportItemsQuery, NDISSupportItemPaginatedResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<GetNDISSupportItemsQueryHandler> _logger;

    public GetNDISSupportItemsQueryHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<GetNDISSupportItemsQueryHandler> logger) : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<NDISSupportItemPaginatedResponse> Handle(GetNDISSupportItemsQuery query, CancellationToken cancellationToken)
    {
        var queryable = _unitOfWork.NDISSupportItemRepository.Query.AsNoTracking();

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
            _logger.LogError(ex, "Error occurred while handling GetNDISSupportItemsQuery");
            return Response.Fail("An error occurred while processing the request.", NDISSupportItemQueryHandlerErrorCodes.InternalError);
        }
    }
}
