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
using CmsBlazor.Security.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Transactions.QueryHandlers;

// The payment methods the CALLING admin can fund a deposit with -- the ones their own back-office
// account owns. Exists because the BackOffice UI has no way to know the caller's user id: it is
// resolved from the token here, exactly as CreateDepositCommandHandler resolves the payer.
public class GetMyPaymentMethodsQueryHandler :
    BasePaginatedHandler<PaymentMethodItemResult, PaymentMethodPaginatedResponse>,
    IRequestHandler<GetMyPaymentMethodsQuery, PaymentMethodPaginatedResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<BackOfficeIdentityEntity> _identityContext;
    private readonly ILogger<GetMyPaymentMethodsQueryHandler> _logger;

    public GetMyPaymentMethodsQueryHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        IIdentityContext<BackOfficeIdentityEntity> identityContext,
        ILogger<GetMyPaymentMethodsQueryHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _identityContext = identityContext;
        _logger = logger;
    }

    public async Task<PaymentMethodPaginatedResponse> Handle(GetMyPaymentMethodsQuery query, CancellationToken cancellationToken)
    {
        var criteria = query.CriteriaRequest;
        try
        {
            // Inside the try: CurrentUser throws when there is no HttpContext to resolve a user from.
            var admin = _identityContext.CurrentUser;

            var queryable = _unitOfWork.PaymentMethodRepository.Query.AsNoTracking().OwnedBy(PartyType.BackOfficeUser, admin.Id);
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
            _logger.LogError(ex, "Error occurred while handling GetMyPaymentMethodsQuery");
            return Response.Fail("An error occurred while processing the request.", TransactionQueryHandlerErrorCodes.InternalError);
        }
    }
}
