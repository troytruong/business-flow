using CmsBlazor.BusinessCommands.BackOffice.Pages.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Responses;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Enums;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.Extensions.Logging;
using CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Responses.DTOs.Transformations;
using CmsBlazor.BusinessCommands.BackOffice.Pages.QueryExtensions;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;

namespace CmsBlazor.BusinessCommands.BackOffice.Pages.QueryHandlers;

public class GetPagesQueryHandler :
BasePaginatedHandler<PageItemResult, PagePaginatedResponse>,
 IRequestHandler<GetPagesQuery, PagePaginatedResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<GetPagesQueryHandler> _logger;

    public GetPagesQueryHandler(IServiceProvider serviceProvider, ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork, ILogger<GetPagesQueryHandler> logger) : base(serviceProvider)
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
