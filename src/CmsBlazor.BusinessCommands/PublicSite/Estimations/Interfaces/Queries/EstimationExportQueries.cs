using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses;
using MediatR;

namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.Interfaces.Queries;

// NotFound is the normal "no export generated yet" case -- the WebUI uses it to decide whether to
// show an Export button or a Download link.
public record GetEstimationExportQuery(Guid EstimationId) : IRequest<EstimationExportResponse>;

public record GetEstimationExportDownloadQuery(Guid EstimationId) : IRequest<EstimationExportDownloadResult>;
