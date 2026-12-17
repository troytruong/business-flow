using CmsBlazor.BusinessCommands.PublicSite.Credits.Interfaces.Queries;
using CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Responses;
using CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.PublicSite.Credits.QueryExtensions;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Security.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.PublicSite.Credits.QueryHandlers;

// The calling consumer's own credit ledger, newest first: deposits in, estimation purchases out.
public class GetMyCreditHistoryQueryHandler :
    BasePaginatedHandler<MyCreditHistoryItemResult, MyCreditHistoryPaginatedResponse>,
    IRequestHandler<GetMyCreditHistoryQuery, MyCreditHistoryPaginatedResponse>
{
    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<ConsumerIdentityEntity> _identityContext;
    private readonly ILogger<GetMyCreditHistoryQueryHandler> _logger;

    public GetMyCreditHistoryQueryHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork,
        IIdentityContext<ConsumerIdentityEntity> identityContext,
        ILogger<GetMyCreditHistoryQueryHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _identityContext = identityContext;
        _logger = logger;
    }

    public async Task<MyCreditHistoryPaginatedResponse> Handle(GetMyCreditHistoryQuery query, CancellationToken cancellationToken)
    {
        var criteria = query.CriteriaRequest;
        try
        {
            // Inside the try: CurrentUser throws when there is no HttpContext.
            var consumerId = _identityContext.CurrentUser.Id;

            var queryable = _unitOfWork.CreditHistoryRepository.Query
                .AsNoTracking()
                .Where(h => h.Credit.OwnerId == consumerId && h.Credit.OwnerType == PartyType.Consumer);
            var totalCount = await queryable.CountAsync(cancellationToken);
            queryable = queryable.BuildQueryWithSearchCriteria(criteria);
            var totalFilteredCount = await queryable.CountAsync(cancellationToken);
            var page = queryable
                .ApplyOrderBy(criteria.GetSortFieldInfoBy(criteria.SortByField), criteria.SortDirection)
                .QueryByPaging(offset: (criteria.PageNumber - 1) * criteria.PageSize, limit: criteria.PageSize);

            // Materialized before mapping: TransactionType is rendered with .ToString(), which EF can't
            // combine with its own enum-to-string conversion.
            var rows = await page
                .Select(h => new { h.Id, h.TransactionId, h.TransactionType, h.Amount, h.BalanceAfter, h.Reason, h.CreatedDate, h.ModifiedDate })
                .ToListAsync(cancellationToken);
            var items = rows
                .Select(h => new MyCreditHistoryItemResult
                {
                    Id = h.Id,
                    TransactionId = h.TransactionId,
                    TransactionType = h.TransactionType.ToString(),
                    Amount = h.Amount,
                    BalanceAfter = h.BalanceAfter,
                    Reason = h.Reason ?? string.Empty,
                    ChangedDate = h.CreatedDate,
                    CreatedDate = h.CreatedDate,
                    ModifiedDate = h.ModifiedDate
                })
                .ToList();
            return await ToResponseAsync(items, totalCount, totalFilteredCount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling GetMyCreditHistoryQuery");
            return Response.Fail("An error occurred while processing the request.", CreditQueryHandlerErrorCodes.InternalError);
        }
    }
}
