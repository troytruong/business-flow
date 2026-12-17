using CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.Interfaces.Queries;
using CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.Models.Responses;
using CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.Models.Responses.DTOs.Transformations;
using CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.QueryExtensions;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Security.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.QueryHandlers;

// The calling consumer's own payment methods -- what they pay for credits with.
public class GetMyPaymentMethodsQueryHandler :
    BasePaginatedHandler<MyPaymentMethodItemResult, MyPaymentMethodPaginatedResponse>,
    IRequestHandler<GetMyPaymentMethodsQuery, MyPaymentMethodPaginatedResponse>
{
    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<ConsumerIdentityEntity> _identityContext;
    private readonly ILogger<GetMyPaymentMethodsQueryHandler> _logger;

    public GetMyPaymentMethodsQueryHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork,
        IIdentityContext<ConsumerIdentityEntity> identityContext,
        ILogger<GetMyPaymentMethodsQueryHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _identityContext = identityContext;
        _logger = logger;
    }

    public async Task<MyPaymentMethodPaginatedResponse> Handle(GetMyPaymentMethodsQuery query, CancellationToken cancellationToken)
    {
        var criteria = query.CriteriaRequest;
        try
        {
            // Inside the try: CurrentUser throws when there is no HttpContext.
            var consumerId = _identityContext.CurrentUser.Id;

            var queryable = _unitOfWork.PaymentMethodRepository.Query.AsNoTracking().Where(p => p.OwnerId == consumerId && p.OwnerType == PartyType.Consumer);
            var totalCount = await queryable.CountAsync(cancellationToken);
            queryable = queryable.BuildQueryWithSearchCriteria(criteria);
            var totalFilteredCount = await queryable.CountAsync(cancellationToken);
            var page = queryable
                .ApplyOrderBy(criteria.GetSortFieldInfoBy(criteria.SortByField), criteria.SortDirection)
                .QueryByPaging(offset: (criteria.PageNumber - 1) * criteria.PageSize, limit: criteria.PageSize);

            var items = (await page.ToListAsync(cancellationToken)).Select(p => p.ToMyItemResult()).ToList();
            return await ToResponseAsync(items, totalCount, totalFilteredCount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling GetMyPaymentMethodsQuery");
            return Response.Fail("An error occurred while processing the request.", PaymentMethodQueryHandlerErrorCodes.InternalError);
        }
    }
}
