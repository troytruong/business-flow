using CmsBlazor.BusinessCommands.PublicSite.Pages.Interfaces.Queries;
using CmsBlazor.BusinessCommands.PublicSite.Pages.Models.Responses;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using CmsBlazor.BusinessCommands.PublicSite.Pages.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.PublicSite.Pages.Models.Enums;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using Microsoft.Extensions.Logging;
using CmsBlazor.BusinessCommands.PublicSite.Pages.Models.Responses.DTOs.Transformations;
using CmsBlazor.BusinessCommands.PublicSite.Pages.QueryExtensions;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;

namespace CmsBlazor.BusinessCommands.PublicSite.Pages.QueryHandlers;

public class GetPagesQueryHandler :
BasePaginatedHandler<PageItemResult, PagePaginatedResponse>,
 IRequestHandler<GetPagesQuery, PagePaginatedResponse>
{
    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;
    private readonly ILogger<GetPagesQueryHandler> _logger;

    public GetPagesQueryHandler(IServiceProvider serviceProvider, ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork, ILogger<GetPagesQueryHandler> logger) : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<PagePaginatedResponse> Handle(GetPagesQuery query, CancellationToken cancellationToken)
    {
        var queryable = _unitOfWork.PageRepository
            .Query
            .AsNoTracking();
        try
        {
            var totalCount = await queryable.CountAsync(cancellationToken);

            queryable = queryable.BuildQueryWithSearchCriteria(query.CriteriaRequest);
            var totalFilteredCount = await queryable.CountAsync(cancellationToken);

            queryable = queryable.ApplyOrderBy(query.CriteriaRequest.GetSortFieldInfoBy(query.CriteriaRequest.SortByField),
                                               query.CriteriaRequest.SortDirection);

            queryable = queryable.QueryByPaging(offset: (query.CriteriaRequest.PageNumber - 1) * query.CriteriaRequest.PageSize,
                                                limit: query.CriteriaRequest.PageSize);

            var items = await queryable.ToItemResultQueryable()
                                       .ToListAsync(cancellationToken);
            return await ToResponseAsync(items,
                                         totalCount,
                                         totalFilteredCount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling GetPagesQuery");
            return Response.Fail("An error occurred while processing the request.", PageQueryHandlerErrorCodes.InternalError);
        }
    }
}
