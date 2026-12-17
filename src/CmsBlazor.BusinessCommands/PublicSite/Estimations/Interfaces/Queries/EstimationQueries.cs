using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Requests;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses;
using MediatR;

namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.Interfaces.Queries;

public record GetMyEstimationsQuery(SearchCriteriaEstimationRequest CriteriaRequest) : IRequest<EstimationPaginatedResponse>;

public record GetEstimationByIdQuery(Guid Id) : IRequest<EstimationResponse>;
