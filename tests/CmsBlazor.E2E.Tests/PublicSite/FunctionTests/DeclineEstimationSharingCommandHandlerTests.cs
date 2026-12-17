using CmsBlazor.BusinessCommands.PublicSite.Estimations.Interfaces.Commands;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Enums;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.E2E.Tests.Infrastructure;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CmsBlazor.E2E.Tests.PublicSite.FunctionTests;

// Sends DeclineEstimationSharingCommand in-process through MediatR -- its validation handler (the
// token lookup) and then its handler, as over HTTP. This can't be an
// e2e-endpoint-test because InviteToken (the handler's only credential, mirroring an unsubscribe
// link) is deliberately never returned by any API response, see EstimationSharedConsumerItemResult.
// An HTTP-level test therefore has no legitimate way to obtain a valid token to call
// POST api/estimation/v1/shared-consumers/decline with. Writing the row directly via the
// repository, the way this test does, is the only way to exercise the handler's real lookup/delete
// behaviour against Postgres.
[Collection("FunctionTest")]
public sealed class DeclineEstimationSharingCommandHandlerTests
{
    private readonly FunctionTestFixture _fx;

    public DeclineEstimationSharingCommandHandlerTests(FunctionTestFixture fixture)
    {
        _fx = fixture;
    }

    [Fact]
    public async Task Handle_with_a_valid_token_deletes_the_row_and_returns_its_data()
    {
        var (estimationId, sharedConsumerId, token) = await CreateSharedConsumerAsync(consumerId: null);

        try
        {
            using (var scope = _fx.CreateScope())
            {
                var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
                var response = await mediator.Send(new DeclineEstimationSharingCommand(token), CancellationToken.None);

                Assert.True(response.Success);
                Assert.NotNull(response.Data);
                Assert.Equal(sharedConsumerId, response.Data!.Id);
                Assert.Contains("decline-me", response.Data.ConsumerEmail);
            }

            using (var scope = _fx.CreateScope())
            {
                var unitOfWork = scope.ServiceProvider.GetRequiredService<ICmsUnitOfWork<ConsumerIdentityEntity>>();
                var stillThere = await unitOfWork.EstimationSharedConsumerRepository.Query
                    .AnyAsync(a => a.Id == sharedConsumerId);
                Assert.False(stillThere);
            }
        }
        finally
        {
            await CleanupEstimationAsync(estimationId);
        }
    }

    [Fact]
    public async Task Handle_with_an_unknown_token_fails_without_throwing()
    {
        using var scope = _fx.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var response = await mediator.Send(
            new DeclineEstimationSharingCommand(Guid.NewGuid().ToString("N")), CancellationToken.None);

        Assert.False(response.Success);
        Assert.Equal(EstimationCommandHandlerErrorCodes.NotFound, response.ErrorCode);
    }

    [Fact]
    public async Task Handle_removes_the_row_even_after_it_has_already_resolved_to_a_real_consumer()
    {
        // "Remove me" is a valid ask whether the row is still pending or has since resolved (e.g.
        // the invited person registered directly, without using the register link, and the token
        // was never invalidated) -- see the handler's own comment.
        var resolvedConsumerId = Guid.NewGuid();
        var (estimationId, sharedConsumerId, token) = await CreateSharedConsumerAsync(resolvedConsumerId);

        try
        {
            using var scope = _fx.CreateScope();
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            var response = await mediator.Send(new DeclineEstimationSharingCommand(token), CancellationToken.None);

            Assert.True(response.Success);
            Assert.Equal(sharedConsumerId, response.Data!.Id);
            Assert.Equal(resolvedConsumerId, response.Data.ConsumerId);
        }
        finally
        {
            await CleanupEstimationAsync(estimationId);
        }
    }

    // Bare Estimation (no line items -- Decline never reads them) plus one SharedConsumer row
    // carrying a known InviteToken. consumerId null models a still-pending invite; a real Guid
    // models an already-resolved one (see the third fact above).
    private async Task<(Guid EstimationId, Guid SharedConsumerId, string Token)> CreateSharedConsumerAsync(Guid? consumerId)
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var token = Guid.NewGuid().ToString("N");

        using var scope = _fx.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<ICmsUnitOfWork<ConsumerIdentityEntity>>();

        var estimation = new EstimationEntity
        {
            OwnerId = Guid.NewGuid(),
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
            ConsumerEmail = $"decline-me-{suffix}@example.com",
            InviteToken = token
        };
        await unitOfWork.EstimationSharedConsumerRepository.AddAsync(sharedConsumer);
        await unitOfWork.SaveChangesAsync();

        return (estimation.Id, sharedConsumer.Id, token);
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
