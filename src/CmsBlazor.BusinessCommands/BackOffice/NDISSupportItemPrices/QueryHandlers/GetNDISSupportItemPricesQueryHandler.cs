using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.QueryExtensions;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.QueryHandlers;

public class GetNDISSupportItemPricesQueryHandler :
    BasePaginatedHandler<NDISSupportItemPriceItemResult, NDISSupportItemPricePaginatedResponse>,
    IRequestHandler<GetNDISSupportItemPricesQuery, NDISSupportItemPricePaginatedResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<GetNDISSupportItemPricesQueryHandler> _logger;

    public GetNDISSupportItemPricesQueryHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<GetNDISSupportItemPricesQueryHandler> logger) : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<NDISSupportItemPricePaginatedResponse> Handle(GetNDISSupportItemPricesQuery query, CancellationToken cancellationToken)
    {
        var queryable = _unitOfWork.NDISSupportItemPriceRepository.Query.AsNoTracking();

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
            _logger.LogError(ex, "Error occurred while handling GetNDISSupportItemPricesQuery");
            return Response.Fail("An error occurred while processing the request.", NDISSupportItemPriceQueryHandlerErrorCodes.InternalError);
        }
    }
}
