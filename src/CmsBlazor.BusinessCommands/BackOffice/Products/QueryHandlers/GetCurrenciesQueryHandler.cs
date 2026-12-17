using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.Products.QueryExtensions;
using CmsBlazor.BusinessCommands.BackOffice.Products.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.QueryHandlers;

public class GetCurrenciesQueryHandler :
    BasePaginatedHandler<CurrencyItemResult, CurrencyPaginatedResponse>,
    IRequestHandler<GetCurrenciesQuery, CurrencyPaginatedResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<GetCurrenciesQueryHandler> _logger;

    public GetCurrenciesQueryHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<GetCurrenciesQueryHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<CurrencyPaginatedResponse> Handle(GetCurrenciesQuery query, CancellationToken cancellationToken)
    {
        var criteria = query.CriteriaRequest;
        try
        {
            var queryable = _unitOfWork.CurrencyRepository.Query.AsNoTracking();
            var totalCount = await queryable.CountAsync(cancellationToken);
            queryable = queryable.BuildQueryWithSearchCriteria(criteria);
            var totalFilteredCount = await queryable.CountAsync(cancellationToken);
            var page = queryable
                .ApplyOrderBy(criteria.GetSortFieldInfoBy(criteria.SortByField), criteria.SortDirection)
                .QueryByPaging(offset: (criteria.PageNumber - 1) * criteria.PageSize, limit: criteria.PageSize);
            var items = await page.ToItemResultQueryable().ToListAsync(cancellationToken);
            return await ToResponseAsync(items, totalCount, totalFilteredCount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling GetCurrenciesQuery");
            return Response.Fail("An error occurred while processing the request.", ProductQueryHandlerErrorCodes.InternalError);
        }
    }
}
