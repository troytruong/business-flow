using CmsBlazor.BusinessCommands.BackOffice.Budgets.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Budgets.QueryExtensions;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses.DTOs.Transformations;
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

// The caller's own deposits into their budget -- money from outside the system (no From party) to
// them -- newest first, Pending ones included: a deposit counts only once an admin completes it.
public class GetMyBudgetDepositsQueryHandler :
    BasePaginatedHandler<TransactionItemResult, TransactionPaginatedResponse>,
    IRequestHandler<GetMyBudgetDepositsQuery, TransactionPaginatedResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<BackOfficeIdentityEntity> _identityContext;
    private readonly ILogger<GetMyBudgetDepositsQueryHandler> _logger;

    public GetMyBudgetDepositsQueryHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        IIdentityContext<BackOfficeIdentityEntity> identityContext,
        ILogger<GetMyBudgetDepositsQueryHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _identityContext = identityContext;
        _logger = logger;
    }

    public async Task<TransactionPaginatedResponse> Handle(GetMyBudgetDepositsQuery query, CancellationToken cancellationToken)
    {
        var criteria = query.CriteriaRequest;
        try
        {
            // Inside the try: CurrentUser throws when there is no HttpContext.
            var ownerId = _identityContext.CurrentUser.Id;

            // Deposits from outside into the caller's own budget.
            var queryable = _unitOfWork.TransactionRepository.Query
                .AsNoTracking()
                .Include(t => t.TransactionParty)
                .Include(t => t.TransactionPayment)
                .Include(t => t.Histories)
                .Where(t => t.TransactionType == TransactionType.Deposit
                    && t.TransactionParty.FromPartyId == null
                    && t.TransactionParty.ToPartyId == ownerId
                    && t.TransactionParty.ToPartyType == PartyType.BackOfficeUser);
            var totalCount = await queryable.CountAsync(cancellationToken);
            queryable = queryable.BuildQueryWithSearchCriteria(criteria);
            var totalFilteredCount = await queryable.CountAsync(cancellationToken);
            var page = queryable
                .ApplyOrderBy(criteria.GetSortFieldInfoBy(criteria.SortByField), criteria.SortDirection)
                .QueryByPaging(offset: (criteria.PageNumber - 1) * criteria.PageSize, limit: criteria.PageSize);

            // Materialized, then mapped -- the item mapping renders enums with .ToString().
            var items = (await page.ToListAsync(cancellationToken)).Select(t => t.ToItemResult()).ToList();
            return await ToResponseAsync(items, totalCount, totalFilteredCount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling GetMyBudgetDepositsQuery");
            return Response.Fail("An error occurred while processing the request.", TransactionQueryHandlerErrorCodes.InternalError);
        }
    }
}
