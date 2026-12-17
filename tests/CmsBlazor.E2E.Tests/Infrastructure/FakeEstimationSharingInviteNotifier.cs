using System.Collections.Concurrent;
using CmsBlazor.Integration.SignalR.Interfaces;
using CmsBlazor.Integration.SignalR.Models;

namespace CmsBlazor.E2E.Tests.Infrastructure;

public sealed record NotifiedInviteSent(Guid OwnerId, EstimationSharingInviteSentMessage Message);

// Test double for IEstimationSharingInviteNotifier -- same reasoning as
// FakeEstimationExportNotifier: FunctionTestFixture is a bare ServiceCollection with no web host,
// so there's no real SignalR Hub/IHubContext to resolve. Registered as a singleton so
// EstimationSharingInviteProcessorTests can assert the real-time push actually fired (and to
// whom), not just that the email was captured.
public sealed class FakeEstimationSharingInviteNotifier : IEstimationSharingInviteNotifier
{
    private readonly ConcurrentQueue<NotifiedInviteSent> _notifications = new();

    public IReadOnlyCollection<NotifiedInviteSent> Notifications => _notifications.ToArray();

    public Task NotifyInviteSentAsync(Guid ownerId, EstimationSharingInviteSentMessage message, CancellationToken cancellationToken = default)
    {
        _notifications.Enqueue(new NotifiedInviteSent(ownerId, message));
        return Task.CompletedTask;
    }

    public NotifiedInviteSent? LastFor(Guid sharedConsumerId) =>
        _notifications.Where(n => n.Message.SharedConsumerId == sharedConsumerId).LastOrDefault();
}
