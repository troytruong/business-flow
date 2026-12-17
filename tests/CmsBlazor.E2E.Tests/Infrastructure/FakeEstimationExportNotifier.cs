using System.Collections.Concurrent;
using CmsBlazor.Integration.SignalR.Interfaces;
using CmsBlazor.Integration.SignalR.Models;

namespace CmsBlazor.E2E.Tests.Infrastructure;

public sealed record NotifiedExportStatusChange(Guid ConsumerId, EstimationExportStatusChangedMessage Message);

// Test double for IEstimationExportNotifier -- FunctionTestFixture is a bare ServiceCollection
// with no web host, so there's no real SignalR Hub/IHubContext to resolve. Registered as a
// singleton so EstimationExportProcessorTests can assert a notification was actually sent (and to
// whom) instead of only asserting on the EstimationExportEntity row itself.
public sealed class FakeEstimationExportNotifier : IEstimationExportNotifier
{
    private readonly ConcurrentQueue<NotifiedExportStatusChange> _notifications = new();

    public IReadOnlyCollection<NotifiedExportStatusChange> Notifications => _notifications.ToArray();

    public Task NotifyExportStatusChangedAsync(Guid consumerId, EstimationExportStatusChangedMessage message, CancellationToken cancellationToken = default)
    {
        _notifications.Enqueue(new NotifiedExportStatusChange(consumerId, message));
        return Task.CompletedTask;
    }

    public NotifiedExportStatusChange? LastFor(Guid estimationId) =>
        _notifications.Where(n => n.Message.EstimationId == estimationId).LastOrDefault();
}
