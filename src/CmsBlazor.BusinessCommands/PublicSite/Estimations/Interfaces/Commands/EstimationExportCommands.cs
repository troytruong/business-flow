using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses;
using MediatR;

namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.Interfaces.Commands;

// Get-or-create: returns the existing export for this estimation untouched if one has already
// been generated, otherwise renders/uploads/persists a new one. See ExportEstimationCommandHandler.
public record ExportEstimationCommand(Guid EstimationId) : IRequest<EstimationExportResponse>;

// Owner-only. Resets an existing export back to Pending and re-enqueues it -- the explicit,
// repeatable "Regenerate" action, deliberately separate from the get-or-create ExportEstimationCommand
// above, same shape as InviteSharedConsumerCommand being its own action apart from Assign. See
// RegenerateEstimationExportCommandHandler.
public record RegenerateEstimationExportCommand(Guid EstimationId) : IRequest<EstimationExportResponse>;
