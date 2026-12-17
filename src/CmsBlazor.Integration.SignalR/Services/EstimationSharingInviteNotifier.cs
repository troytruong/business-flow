using CmsBlazor.Integration.SignalR.Hubs;
using CmsBlazor.Integration.SignalR.Interfaces;
using CmsBlazor.Integration.SignalR.Models;
using Microsoft.AspNetCore.SignalR;

namespace CmsBlazor.Integration.SignalR.Services;

// Deliberately reuses EstimationExportHub/its IHubContext rather than standing up a second Hub --
// the hub's own mechanics (join a group keyed by the connection's own authenticated consumer id,
// push named messages to that group) aren't export-specific, only its route/class name are. A
// second Hub would mean PublicSite.WebUI opening a second WebSocket per circuit just to receive one
// more message type on the same already-connected owner. GroupNameFor(ownerId) works unchanged --
// the estimation owner is a consumer like any other.
public sealed class EstimationSharingInviteNotifier : IEstimationSharingInviteNotifier
{
    // The method name PublicSite.WebUI's HubConnection.On<T>("EstimationSharingInviteSent", ...)
    // subscribes to -- see EstimationExportNotifier.MethodName for why this is a named constant.
    public const string MethodName = "EstimationSharingInviteSent";

    private readonly IHubContext<EstimationExportHub> _hubContext;

    public EstimationSharingInviteNotifier(IHubContext<EstimationExportHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public Task NotifyInviteSentAsync(Guid ownerId, EstimationSharingInviteSentMessage message, CancellationToken cancellationToken = default)
    {
        return _hubContext.Clients
            .Group(EstimationExportHub.GroupNameFor(ownerId))
            .SendAsync(MethodName, message, cancellationToken);
    }
}
