using CmsBlazor.BusinessCommands.BackOffice.Consumers.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.QueryExtensions;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Consumers.QueryHandlers;

// Reads the credit history through the SAME ICmsUnitOfWork the command handlers write through --
// credits live in cms_blazor with the transactions that move them. Only the "does this consumer
// exist" check goes to IConsumerUnitOfWork.
public class GetConsumerCreditHistoryQueryHandler :
    BasePaginatedHandler<ConsumerCreditHistoryItemResult, ConsumerCreditHistoryPaginatedResponse>,
    IRequestHandler<GetConsumerCreditHistoryQuery, ConsumerCreditHistoryPaginatedResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly IConsumerUnitOfWork<BackOfficeIdentityEntity> _consumerUnitOfWork;
    private readonly ILogger<GetConsumerCreditHistoryQueryHandler> _logger;

    public GetConsumerCreditHistoryQueryHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        IConsumerUnitOfWork<BackOfficeIdentityEntity> consumerUnitOfWork,
        ILogger<GetConsumerCreditHistoryQueryHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _consumerUnitOfWork = consumerUnitOfWork;
        _logger = logger;
    }

    public async Task<ConsumerCreditHistoryPaginatedResponse> Handle(GetConsumerCreditHistoryQuery query, CancellationToken cancellationToken)
    {
        var criteria = query.CriteriaRequest;
        try
        {
            // The consumer exists -- its validation handler checked. One who never had a credit transaction has an
            // empty page, not a 404.
            var queryable = _unitOfWork.CreditHistoryRepository.Query
                .AsNoTracking()
                .Where(h => h.Credit.OwnerId == query.ConsumerId && h.Credit.OwnerType == PartyType.Consumer);
            var totalCount = await queryable.CountAsync(cancellationToken);
            queryable = queryable.BuildQueryWithSearchCriteria(criteria);
            var totalFilteredCount = await queryable.CountAsync(cancellationToken);
            var page = queryable
                .ApplyOrderBy(criteria.GetSortFieldInfoBy(criteria.SortByField), criteria.SortDirection)
                .QueryByPaging(offset: (criteria.PageNumber - 1) * criteria.PageSize, limit: criteria.PageSize);

            // Materialized, then mapped -- TransactionType is rendered with .ToString(), which can't be combined
            // with the column's own enum-to-string conversion.
            var rows = await page
                .Select(h => new { h.Id, h.TransactionId, h.TransactionType, h.Amount, h.BalanceAfter, h.Reason, h.CreatedDate, h.ModifiedDate })
                .ToListAsync(cancellationToken);
            var items = rows
                .Select(h => new ConsumerCreditHistoryItemResult
                {
                    Id = h.Id,
                    TransactionId = h.TransactionId,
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
            _logger.LogError(ex, "Error occurred while handling GetConsumerCreditHistoryQuery for {ConsumerId}", query.ConsumerId);
            return Response.Fail("An error occurred while processing the request.", ConsumerQueryHandlerErrorCodes.InternalError);
        }
    }
}
