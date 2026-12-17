using CmsBlazor.BusinessCommands.PublicSite.Estimations.Interfaces.Queries;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Security.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.QueryHandlers;

public class GetEstimationExportQueryHandler :
    BaseHandler<EstimationExportItemResult, EstimationExportResponse>,
    IRequestHandler<GetEstimationExportQuery, EstimationExportResponse>
{
    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<ConsumerIdentityEntity> _identityContext;
    private readonly ILogger<GetEstimationExportQueryHandler> _logger;

    public GetEstimationExportQueryHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork,
        IIdentityContext<ConsumerIdentityEntity> identityContext,
        ILogger<GetEstimationExportQueryHandler> logger) : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _identityContext = identityContext;
        _logger = logger;
    }

    public async Task<EstimationExportResponse> Handle(GetEstimationExportQuery query, CancellationToken cancellationToken)
    {
        try
        {
            var consumer = _identityContext.CurrentUser;

            // Access is checked via a join back to Estimations rather than trusting EstimationId
            // alone -- visible to the owner OR an assigned consumer, same NotFound-not-Forbidden
            // reasoning as elsewhere.
            var export = await _unitOfWork.EstimationExportRepository.Query
                .AsNoTracking()
                .Where(e => e.EstimationId == query.EstimationId &&
                    (e.Estimation.OwnerId == consumer.Id || e.Estimation.SharedConsumers.Any(a => a.ConsumerId == consumer.Id)))
                .FirstAsync(cancellationToken); // it exists -- its validation handler checked

            return await ToResponseAsync(export.ToItemResult());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling GetEstimationExportQuery for {EstimationId}", query.EstimationId);
            return Response.Fail("An error occurred while processing the request.", EstimationQueryHandlerErrorCodes.InternalError);
        }
    }
}
