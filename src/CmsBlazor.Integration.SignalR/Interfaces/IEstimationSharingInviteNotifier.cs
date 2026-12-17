using CmsBlazor.Integration.SignalR.Models;

namespace CmsBlazor.Integration.SignalR.Interfaces;

// Lets EstimationSharingInviteProcessor (a Hangfire job, in BusinessCommands) push a real-time
// confirmation to the estimation's OWNER once an invite email actually goes out, without
// BusinessCommands taking a dependency on PublicSite.WebApi (where the Hub actually lives) -- same
// shape as IEstimationExportNotifier, which this shares its underlying Hub/connection with (see
// EstimationSharingInviteNotifier's own comment) rather than opening a second one.
public interface IEstimationSharingInviteNotifier
{
    Task NotifyInviteSentAsync(Guid ownerId, EstimationSharingInviteSentMessage message, CancellationToken cancellationToken = default);
}
