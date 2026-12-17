using CmsBlazor.Integration.SignalR.Hubs;
using CmsBlazor.Integration.SignalR.Interfaces;
using CmsBlazor.Integration.SignalR.Models;
using Microsoft.AspNetCore.SignalR;

namespace CmsBlazor.Integration.SignalR.Services;

public sealed class EstimationExportNotifier : IEstimationExportNotifier
{
    // The method name the WebUI's HubConnection.On<T>("EstimationExportStatusChanged", ...)
    // subscribes to -- a plain string because SignalR client/server invocation always is, but the
    // one place that matters is documented here rather than duplicated as a magic string.
    public const string MethodName = "EstimationExportStatusChanged";

    private readonly IHubContext<EstimationExportHub> _hubContext;

    public EstimationExportNotifier(IHubContext<EstimationExportHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public Task NotifyExportStatusChangedAsync(Guid consumerId, EstimationExportStatusChangedMessage message, CancellationToken cancellationToken = default)
    {
        return _hubContext.Clients
            .Group(EstimationExportHub.GroupNameFor(consumerId))
            .SendAsync(MethodName, message, cancellationToken);
    }
}
