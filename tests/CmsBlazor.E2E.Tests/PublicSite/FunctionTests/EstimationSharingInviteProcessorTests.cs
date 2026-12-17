using CmsBlazor.BusinessCommands.PublicSite.Estimations.BackgroundJobs;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.E2E.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CmsBlazor.E2E.Tests.PublicSite.FunctionTests;

// Calls EstimationSharingInviteProcessor.ProcessAsync directly, in-process -- this is the job
// InviteSharedConsumerCommandHandler enqueues (POST /api/estimation/v1/{id}/shared-consumers/{sharedConsumerId}/invite
// is covered separately by an e2e-endpoint-test, which asserts the HTTP contract/InvitedDate stamp
// but has no way to observe whether an email actually went out). FakeEmailSender is what makes the
// send itself observable here.
[Collection("FunctionTest")]
public sealed class EstimationSharingInviteProcessorTests
{
    private readonly FunctionTestFixture _fx;

    public EstimationSharingInviteProcessorTests(FunctionTestFixture fixture)
    {
        _fx = fixture;
    }

    [Fact]
    public async Task ProcessAsync_sends_an_invite_email_with_register_and_decline_links()
    {
        var (estimationId, sharedConsumerId, ownerId, consumerEmail, inviteToken) = await CreateSharedConsumerAsync(consumerId: null);

        try
        {
            using (var scope = _fx.CreateScope())
            {
                var processor = scope.ServiceProvider.GetRequiredService<EstimationSharingInviteProcessor>();
                await processor.ProcessAsync(estimationId, sharedConsumerId);
            }

            var email = _fx.EmailSender.LastEmailTo(consumerEmail);
            Assert.NotNull(email);
            Assert.Equal("You've been invited to view an NDIS estimate", email!.Subject);
            Assert.Contains($"/register?email={Uri.EscapeDataString(consumerEmail)}", email.HtmlBody);
            Assert.Contains($"/estimate-invite/decline?token={inviteToken}", email.HtmlBody);

            // The real-time push to the owner -- the point of this whole processor per the user's
            // ask, not just an email side effect.
            var notification = _fx.InviteNotifier.LastFor(sharedConsumerId);
            Assert.NotNull(notification);
            Assert.Equal(ownerId, notification!.OwnerId);
            Assert.Equal(estimationId, notification.Message.EstimationId);
            Assert.Equal(consumerEmail, notification.Message.ConsumerEmail);
            Assert.Equal("Sent", notification.Message.Status);
        }
        finally
        {
            await CleanupEstimationAsync(estimationId);
        }
    }

    [Fact]
    public async Task ProcessAsync_when_the_row_has_already_resolved_sends_nothing()
    {
        // Models the race InviteSharedConsumerCommandHandler's own pre-check narrows but can't
        // fully close: the target registered (or the row otherwise resolved) between enqueue and
        // dequeue.
        var (estimationId, sharedConsumerId, _, consumerEmail, _) = await CreateSharedConsumerAsync(consumerId: Guid.NewGuid());

        try
        {
            using var scope = _fx.CreateScope();
            var processor = scope.ServiceProvider.GetRequiredService<EstimationSharingInviteProcessor>();
            await processor.ProcessAsync(estimationId, sharedConsumerId);

            Assert.Null(_fx.EmailSender.LastEmailTo(consumerEmail));
            Assert.Null(_fx.InviteNotifier.LastFor(sharedConsumerId));
        }
        finally
        {
            await CleanupEstimationAsync(estimationId);
        }
    }

    [Fact]
    public async Task ProcessAsync_when_the_row_no_longer_exists_does_not_throw()
    {
        using var scope = _fx.CreateScope();
        var processor = scope.ServiceProvider.GetRequiredService<EstimationSharingInviteProcessor>();

        // Models the row being removed (RemoveSharedConsumer) between enqueue and dequeue -- the
        // job should log and return, not throw and trip Hangfire's automatic-retry filter for
        // something retrying can never fix.
        await processor.ProcessAsync(Guid.NewGuid(), Guid.NewGuid());
    }

    // Bare Estimation (no line items -- the processor never reads them) plus one SharedConsumer
    // row carrying a known InviteToken. consumerId null models a still-pending invite; a real Guid
    // models an already-resolved one.
    private async Task<(Guid EstimationId, Guid SharedConsumerId, Guid OwnerId, string ConsumerEmail, string InviteToken)> CreateSharedConsumerAsync(Guid? consumerId)
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var token = Guid.NewGuid().ToString("N");
        var ownerId = Guid.NewGuid();
        var consumerEmail = $"invite-me-{suffix}@example.com";

        using var scope = _fx.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<ICmsUnitOfWork<ConsumerIdentityEntity>>();

        var estimation = new EstimationEntity
        {
            OwnerId = ownerId,
            OwnerFullName = $"Direct Test Owner {suffix}",
            OwnerEmail = $"direct-owner-{suffix}@example.com"
        };
        await unitOfWork.EstimationRepository.AddAsync(estimation);
        await unitOfWork.SaveChangesAsync();

        var sharedConsumer = new EstimationSharedConsumerEntity
        {
            EstimationId = estimation.Id,
            ConsumerId = consumerId,
            ConsumerFullName = consumerId.HasValue ? $"Direct Test Consumer {suffix}" : string.Empty,
            ConsumerEmail = consumerEmail,
            InviteToken = token
        };
        await unitOfWork.EstimationSharedConsumerRepository.AddAsync(sharedConsumer);
        await unitOfWork.SaveChangesAsync();

        return (estimation.Id, sharedConsumer.Id, ownerId, consumerEmail, token);
    }

    private async Task CleanupEstimationAsync(Guid estimationId)
    {
        using var scope = _fx.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<ICmsUnitOfWork<ConsumerIdentityEntity>>();
        var estimation = await unitOfWork.EstimationRepository.Query.SingleAsync(e => e.Id == estimationId);
        await unitOfWork.EstimationRepository.RemoveAsync(estimation);
        await unitOfWork.SaveChangesAsync();
    }
}
