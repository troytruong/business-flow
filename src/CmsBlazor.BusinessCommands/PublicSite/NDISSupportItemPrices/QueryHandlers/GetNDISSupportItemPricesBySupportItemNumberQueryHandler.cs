using CmsBlazor.BusinessCommands.PublicSite.NDISSupportItemPrices.QueryExtensions;
using CmsBlazor.BusinessCommands.PublicSite.NDISSupportItemPrices.Interfaces.Queries;
using CmsBlazor.BusinessCommands.PublicSite.NDISSupportItemPrices.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.NDISSupportItemPrices.Models.Responses;
using CmsBlazor.BusinessCommands.PublicSite.NDISSupportItemPrices.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.PublicSite.NDISSupportItemPrices.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.PublicSite.NDISSupportItemPrices.QueryHandlers;

public class GetNDISSupportItemPricesBySupportItemNumberQueryHandler :
    BasePaginatedHandler<NDISSupportItemPriceItemResult, NDISSupportItemPricePaginatedResponse>,
    IRequestHandler<GetNDISSupportItemPricesBySupportItemNumberQuery, NDISSupportItemPricePaginatedResponse>
{
    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;
    private readonly ILogger<GetNDISSupportItemPricesBySupportItemNumberQueryHandler> _logger;

    public GetNDISSupportItemPricesBySupportItemNumberQueryHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork,
        ILogger<GetNDISSupportItemPricesBySupportItemNumberQueryHandler> logger) : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<NDISSupportItemPricePaginatedResponse> Handle(GetNDISSupportItemPricesBySupportItemNumberQuery query, CancellationToken cancellationToken)
    {
        var queryable = _unitOfWork.NDISSupportItemPriceRepository.Query
            .AsNoTracking()
            .QueryBySupportItemNumber(query.SupportItemNumber);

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
            _logger.LogError(ex, "Error occurred while handling GetNDISSupportItemPricesBySupportItemNumberQuery for {SupportItemNumber}", query.SupportItemNumber);
            return Response.Fail("An error occurred while processing the request.", NDISSupportItemPriceQueryHandlerErrorCodes.InternalError);
        }
    }
}
