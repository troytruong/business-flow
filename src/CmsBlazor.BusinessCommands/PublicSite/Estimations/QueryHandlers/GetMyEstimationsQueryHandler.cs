using CmsBlazor.BusinessCommands.PublicSite.Estimations.QueryExtensions;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Interfaces.Queries;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Security.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.QueryHandlers;

public class GetMyEstimationsQueryHandler :
    BasePaginatedHandler<EstimationItemResult, EstimationPaginatedResponse>,
    IRequestHandler<GetMyEstimationsQuery, EstimationPaginatedResponse>
{
    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<ConsumerIdentityEntity> _identityContext;
    private readonly ILogger<GetMyEstimationsQueryHandler> _logger;

    public GetMyEstimationsQueryHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork,
        IIdentityContext<ConsumerIdentityEntity> identityContext,
        ILogger<GetMyEstimationsQueryHandler> logger) : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _identityContext = identityContext;
        _logger = logger;
    }

    public async Task<EstimationPaginatedResponse> Handle(GetMyEstimationsQuery query, CancellationToken cancellationToken)
    {
        var consumer = _identityContext.CurrentUser;

        // Estimations this consumer owns, PLUS estimations they've been given view-only access to
        // (see EstimationSharedConsumerEntity) -- never another consumer's estimation they have
        // no relationship to. EstimationItemResult.IsOwner tells the two apart in the response.
        // The second SharedConsumers.Any() arm matches a still-PENDING invite (ConsumerId null)
        // by this consumer's own email -- see EstimationSharedConsumerEntity's comment. Read-only
        // here; GetEstimationByIdQueryHandler is where a matching pending row actually gets
        // resolved (ConsumerId/ConsumerFullName backfilled) once viewed.
        var queryable = _unitOfWork.EstimationRepository.Query
            .AsNoTracking()
            .Where(e => e.OwnerId == consumer.Id || e.SharedConsumers.Any(a =>
                a.ConsumerId == consumer.Id || (a.ConsumerId == null && a.ConsumerEmail == consumer.Email)));

        try
        {
            var totalCount = await queryable.CountAsync(cancellationToken);

            queryable = queryable.BuildQueryWithSearchCriteria(query.CriteriaRequest);

            // Not a plain entity-column predicate (needs the catalogue's own NDISSupportItem table),
            // so it's applied here rather than in EstimationQueryHandlerExtensions -- a correlated
            // subquery against the same DbContext, translated as a semi-join by EF Core.
            if (query.CriteriaRequest.SupportCategoryNumber.HasValue)
            {
                var ndisSupportItemIdsInCategory = _unitOfWork.NDISSupportItemRepository.Query
                    .Where(si => si.NDISSupportCategory.SupportCategoryNumber == query.CriteriaRequest.SupportCategoryNumber.Value)
                    .Select(si => si.Id);

                queryable = queryable.Where(e => e.EstimationSupportItemPrices.Any(l => ndisSupportItemIdsInCategory.Contains(l.NDISSupportItemId)));
            }

            var totalFilteredCount = await queryable.CountAsync(cancellationToken);

            queryable = queryable.ApplyOrderBy(
                query.CriteriaRequest.GetSortFieldInfoBy(query.CriteriaRequest.SortByField),
                query.CriteriaRequest.SortDirection);

            queryable = queryable
                .Skip((query.CriteriaRequest.PageNumber - 1) * query.CriteriaRequest.PageSize)
                .Take(query.CriteriaRequest.PageSize);

            // ToItemResult() reads the already-loaded EstimationSupportItemPrices collection, so
            // the lines must be included and the entities materialized before mapping — unlike
            // NDISSupportCategories' ToItemResultQueryable(), this can't be a pure SQL projection.
            var entities = await queryable
                .Include(e => e.EstimationSupportItemPrices)
                .Include(e => e.SharedConsumers)
                .ToListAsync(cancellationToken);

            var items = entities.Select(e => e.ToItemResult(consumer.Id)).ToList();
            return await ToResponseAsync(items, totalCount, totalFilteredCount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling GetMyEstimationsQuery");
            return Response.Fail("An error occurred while processing the request.", EstimationQueryHandlerErrorCodes.InternalError);
        }
    }
}
