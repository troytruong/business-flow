using CmsBlazor.BusinessCommands.BackOffice.Budgets.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Budgets.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Budgets.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Budgets.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.Budgets.QueryExtensions;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Security.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Budgets.QueryHandlers;

// Every movement in or out of a budget, newest first -- each one names the transaction behind it.
public class GetBudgetHistoryQueryHandler :
    BasePaginatedHandler<BudgetHistoryItemResult, BudgetHistoryPaginatedResponse>,
    IRequestHandler<GetBudgetHistoryQuery, BudgetHistoryPaginatedResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly IBackOfficeUnitOfWork<BackOfficeIdentityEntity> _backOfficeUnitOfWork;
    private readonly IIdentityContext<BackOfficeIdentityEntity> _identityContext;
    private readonly ILogger<GetBudgetHistoryQueryHandler> _logger;

    public GetBudgetHistoryQueryHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        IBackOfficeUnitOfWork<BackOfficeIdentityEntity> backOfficeUnitOfWork,
        IIdentityContext<BackOfficeIdentityEntity> identityContext,
        ILogger<GetBudgetHistoryQueryHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _backOfficeUnitOfWork = backOfficeUnitOfWork;
        _identityContext = identityContext;
        _logger = logger;
    }

    public async Task<BudgetHistoryPaginatedResponse> Handle(GetBudgetHistoryQuery query, CancellationToken cancellationToken)
    {
        var criteria = query.CriteriaRequest;
        try
        {
            // Inside the try: CurrentUser throws when there is no HttpContext.
            var ownerId = query.OwnerId ?? _identityContext.CurrentUser.Id;

            // Filters ignored so a currency the owner has since REMOVED from their budget keeps its history: the
            // ledger is the record of every movement, whatever the budget holds now.
            var queryable = _unitOfWork.BudgetHistoryRepository.Query
                .AsNoTracking()
                .IgnoreQueryFilters()
                .Where(h => h.Budget.OwnerId == ownerId && h.Budget.OwnerType == PartyType.BackOfficeUser);
            var totalCount = await queryable.CountAsync(cancellationToken);
            queryable = queryable.BuildQueryWithSearchCriteria(criteria);
            var totalFilteredCount = await queryable.CountAsync(cancellationToken);
            var page = queryable
                .ApplyOrderBy(criteria.GetSortFieldInfoBy(criteria.SortByField), criteria.SortDirection)
                .QueryByPaging(offset: (criteria.PageNumber - 1) * criteria.PageSize, limit: criteria.PageSize);

            // Materialized, then mapped -- TransactionType is rendered with .ToString(), which can't be combined
            // with the column's own enum-to-string conversion.
            var rows = await page
                .Select(h => new { h.Id, h.TransactionId, h.Budget.CurrencyCode, h.TransactionType, h.Amount, h.BalanceAfter, h.Reason, h.CreatedDate, h.ModifiedDate })
                .ToListAsync(cancellationToken);
            var items = rows
                .Select(h => new BudgetHistoryItemResult
                {
                    Id = h.Id,
                    TransactionId = h.TransactionId,
                    CurrencyCode = h.CurrencyCode,
                    TransactionType = h.TransactionType.ToString(),
                    Amount = h.Amount,
                    BalanceAfter = h.BalanceAfter,
                    Reason = h.Reason,
                    ChangedDate = h.CreatedDate,
                    CreatedDate = h.CreatedDate,
                    ModifiedDate = h.ModifiedDate
                })
                .ToList();
            return await ToResponseAsync(items, totalCount, totalFilteredCount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling GetBudgetHistoryQuery for {OwnerId}", query.OwnerId);
            return Response.Fail("An error occurred while processing the request.", BudgetQueryHandlerErrorCodes.InternalError);
        }
    }
}
