using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.QueryExtensions;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Transactions.QueryHandlers;

// A consumer's own payment methods. Consumers keep them, but never fund anything with them: a
// deposit is always paid from the calling admin's funds, and a consumer only spends credits.
public class GetPaymentMethodsQueryHandler :
    BasePaginatedHandler<PaymentMethodItemResult, PaymentMethodPaginatedResponse>,
    IRequestHandler<GetPaymentMethodsQuery, PaymentMethodPaginatedResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly IConsumerUnitOfWork<BackOfficeIdentityEntity> _consumerUnitOfWork;
    private readonly ILogger<GetPaymentMethodsQueryHandler> _logger;

    public GetPaymentMethodsQueryHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        IConsumerUnitOfWork<BackOfficeIdentityEntity> consumerUnitOfWork,
        ILogger<GetPaymentMethodsQueryHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _consumerUnitOfWork = consumerUnitOfWork;
        _logger = logger;
    }

    public async Task<PaymentMethodPaginatedResponse> Handle(GetPaymentMethodsQuery query, CancellationToken cancellationToken)
    {
        var criteria = query.CriteriaRequest;
        try
        {
            // The consumer exists -- its validation handler checked.
            var queryable = _unitOfWork.PaymentMethodRepository.Query.AsNoTracking().OwnedBy(PartyType.Consumer, query.ConsumerId);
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
            _logger.LogError(ex, "Error occurred while handling GetPaymentMethodsQuery for consumer {ConsumerId}", query.ConsumerId);
            return Response.Fail("An error occurred while processing the request.", TransactionQueryHandlerErrorCodes.InternalError);
        }
    }
}
