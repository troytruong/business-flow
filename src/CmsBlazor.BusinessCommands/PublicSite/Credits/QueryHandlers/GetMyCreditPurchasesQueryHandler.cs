using CmsBlazor.BusinessCommands.PublicSite.Credits.Interfaces.Queries;
using CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Responses;
using CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Responses.DTOs.Transformations;
using CmsBlazor.BusinessCommands.PublicSite.Credits.QueryExtensions;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.Database.Cms.Constants;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Security.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.PublicSite.Credits.QueryHandlers;

// Every credit sale to the calling consumer -- ones they bought themselves and ones an admin sold
// them -- newest first. A Pending one has credited nothing yet; the credits arrive when an admin
// completes it.
public class GetMyCreditPurchasesQueryHandler :
    BasePaginatedHandler<CreditPurchaseItemResult, CreditPurchasePaginatedResponse>,
    IRequestHandler<GetMyCreditPurchasesQuery, CreditPurchasePaginatedResponse>
{
    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<ConsumerIdentityEntity> _identityContext;
    private readonly ILogger<GetMyCreditPurchasesQueryHandler> _logger;

    public GetMyCreditPurchasesQueryHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork,
        IIdentityContext<ConsumerIdentityEntity> identityContext,
        ILogger<GetMyCreditPurchasesQueryHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _identityContext = identityContext;
        _logger = logger;
    }

    public async Task<CreditPurchasePaginatedResponse> Handle(GetMyCreditPurchasesQuery query, CancellationToken cancellationToken)
    {
        var criteria = query.CriteriaRequest;
        try
        {
            // Inside the try: CurrentUser throws when there is no HttpContext.
            var consumerId = _identityContext.CurrentUser.Id;

            var queryable = _unitOfWork.TransactionRepository.Query
                .AsNoTracking()
                .Include(t => t.TransactionPayment)
                .Where(t => t.TransactionType == TransactionType.Deposit
                    && t.ProductCode == ProductCodes.Credit
                    && t.TransactionParty.ToPartyId == consumerId
                    && t.TransactionParty.ToPartyType == PartyType.Consumer);
            var totalCount = await queryable.CountAsync(cancellationToken);
            queryable = queryable.BuildQueryWithSearchCriteria(criteria);
            var totalFilteredCount = await queryable.CountAsync(cancellationToken);
            var page = queryable
                .ApplyOrderBy(criteria.GetSortFieldInfoBy(criteria.SortByField), criteria.SortDirection)
                .QueryByPaging(offset: (criteria.PageNumber - 1) * criteria.PageSize, limit: criteria.PageSize);

            var items = (await page.ToListAsync(cancellationToken)).Select(t => t.ToCreditPurchaseItemResult()).ToList();
            return await ToResponseAsync(items, totalCount, totalFilteredCount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling GetMyCreditPurchasesQuery");
            return Response.Fail("An error occurred while processing the request.", CreditQueryHandlerErrorCodes.InternalError);
        }
    }
}
