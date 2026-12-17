using System.Text;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.BackgroundJobs;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.E2E.Tests.Infrastructure;
using CmsBlazor.Storage.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CmsBlazor.E2E.Tests.PublicSite.FunctionTests;

// Calls EstimationExportProcessor.ProcessAsync directly, in-process, against a real Postgres
// database and a real headless-Chromium PDF render -- no HTTP, no Hangfire dispatch
// (ExportEstimationCommandHandler's enqueue-after-commit ordering is covered by an
// e2e-endpoint-test instead). This isolates the processor's own render/upload/status-transition
// behavior, which is where a "Completed" row with a missing or corrupt blob would actually surface.
[Collection("FunctionTest")]
public sealed class EstimationExportProcessorTests
{
    private readonly FunctionTestFixture _fx;

    public EstimationExportProcessorTests(FunctionTestFixture fixture)
    {
        _fx = fixture;
    }

    [Fact]
    public async Task ProcessAsync_renders_a_real_pdf_and_marks_the_export_completed()
    {
        var fixtureIds = await CreatePendingExportAsync();

        try
        {
            using (var scope = _fx.CreateScope())
            {
                var processor = scope.ServiceProvider.GetRequiredService<EstimationExportProcessor>();
                await processor.ProcessAsync(fixtureIds.ExportId);
            }

            using (var scope = _fx.CreateScope())
            {
                var unitOfWork = scope.ServiceProvider.GetRequiredService<ICmsUnitOfWork<ConsumerIdentityEntity>>();
                var export = await unitOfWork.EstimationExportRepository.Query.SingleAsync(e => e.Id == fixtureIds.ExportId);

                Assert.Equal(EstimationExportStatus.Completed, export.Status);
                Assert.Equal("application/pdf", export.ContentType);
                Assert.True(export.SizeInBytes > 0);
                Assert.NotEmpty(export.BlobName);
                Assert.Null(export.ErrorMessage);
                Assert.NotNull(export.StartedAt);
                Assert.NotNull(export.CompletedAt);

                // Confirms the render pipeline actually produced and uploaded a real PDF -- not just
                // that SaveChanges didn't throw. A "Completed" row whose blob was never written or is
                // corrupt would still pass every assertion above.
                var fileStorageService = scope.ServiceProvider.GetRequiredService<IFileStorageService>();
                await using var content = await fileStorageService.DownloadAsync(export.BlobName);
                Assert.NotNull(content);

                var header = new byte[5];
                await content.ReadExactlyAsync(header);
                Assert.Equal("%PDF-", Encoding.ASCII.GetString(header));

                // Confirms the real-time push (see IEstimationExportNotifier) actually fires, and
                // fires at the right consumer -- FakeEstimationExportNotifier stands in for the
                // real SignalR hub, which this bare-ServiceCollection fixture has no web host to run.
                var notification = _fx.ExportNotifier.LastFor(fixtureIds.EstimationId);
                Assert.NotNull(notification);
                Assert.Equal(fixtureIds.ConsumerId, notification!.ConsumerId);
                Assert.Equal(fixtureIds.ExportId, notification.Message.ExportId);
                Assert.Equal("Completed", notification.Message.Status);
                Assert.Equal(export.FileName, notification.Message.FileName);
            }
        }
        finally
        {
            // NDISSupportCategory/NDISRegistrationGroup/NDISSupportItem/NDISSupportItemPrice are soft-deletable
            // and globally filtered out of Query by default, so this test's fixture rows never
            // count towards another test's global CountAsync() assertion -- e.g.
            // NDISSupportCatalogueImportProcessorTests' real-catalogue test asserts an exact
            // NDISSupportItemRepository.Query.CountAsync(), and this collection's tests share ONE
            // never-reset database with no guaranteed run order across test classes. Cleaning up
            // in a finally (not just on the happy path) matters for the same reason.
            await CleanupAsync(fixtureIds);
        }
    }

    // Drives ProcessAsync's own regenerate-cleanup logic directly rather than going through
    // RegenerateEstimationExportCommandHandler -- that handler reads IIdentityContext.CurrentUser
    // to authorize the caller, which throws with no HttpContext in this bare-ServiceCollection
    // fixture (see the hangfire-background-jobs skill's no-HttpContext rule; the handler isn't a
    // background job, so it doesn't get that carve-out). The handler's own owner/in-progress
    // guards are covered over real HTTP by EstimationControllerTests instead; this test isolates
    // what only the processor can prove: given a row reset back to Pending with a stale BlobName
    // still on it (exactly what the handler leaves behind), does a second ProcessAsync run
    // actually upload a new PDF and delete the old one.
    [Fact]
    public async Task ProcessAsync_on_a_regenerated_row_deletes_the_previous_blob_and_uploads_a_new_one()
    {
        var fixtureIds = await CreatePendingExportAsync();

        try
        {
            string firstBlobName;
            using (var scope = _fx.CreateScope())
            {
                var processor = scope.ServiceProvider.GetRequiredService<EstimationExportProcessor>();
                await processor.ProcessAsync(fixtureIds.ExportId);
            }

            using (var scope = _fx.CreateScope())
            {
                var unitOfWork = scope.ServiceProvider.GetRequiredService<ICmsUnitOfWork<ConsumerIdentityEntity>>();
                var export = await unitOfWork.EstimationExportRepository.Query.SingleAsync(e => e.Id == fixtureIds.ExportId);
                Assert.Equal(EstimationExportStatus.Completed, export.Status);
                firstBlobName = export.BlobName;
                Assert.NotEmpty(firstBlobName);

                // Mirrors exactly what RegenerateEstimationExportCommandHandler resets -- BlobName
                // deliberately left in place so the processor can find and clean up the stale blob.
                export.Status = EstimationExportStatus.Pending;
                export.ErrorMessage = null;
                export.StartedAt = null;
                export.CompletedAt = null;
                export.FileName = string.Empty;
                export.ContentType = string.Empty;
                export.SizeInBytes = 0;
                await unitOfWork.SaveChangesAsync();
            }

            using (var scope = _fx.CreateScope())
            {
                var processor = scope.ServiceProvider.GetRequiredService<EstimationExportProcessor>();
                await processor.ProcessAsync(fixtureIds.ExportId);
            }

            using (var scope = _fx.CreateScope())
            {
                var unitOfWork = scope.ServiceProvider.GetRequiredService<ICmsUnitOfWork<ConsumerIdentityEntity>>();
                var export = await unitOfWork.EstimationExportRepository.Query.SingleAsync(e => e.Id == fixtureIds.ExportId);
                Assert.Equal(EstimationExportStatus.Completed, export.Status);
                Assert.NotEmpty(export.BlobName);
                Assert.NotEqual(firstBlobName, export.BlobName);

                var fileStorageService = scope.ServiceProvider.GetRequiredService<IFileStorageService>();

                await using var newContent = await fileStorageService.DownloadAsync(export.BlobName);
                Assert.NotNull(newContent);
                var header = new byte[5];
                await newContent.ReadExactlyAsync(header);
                Assert.Equal("%PDF-", Encoding.ASCII.GetString(header));

                // The previous blob was deleted as part of the regenerate cleanup.
                var oldContent = await fileStorageService.DownloadAsync(firstBlobName);
                Assert.Null(oldContent);
            }
        }
        finally
        {
            await CleanupAsync(fixtureIds);
        }
    }

    // Builds the minimal real catalogue + estimation graph EstimationExportProcessor needs:
    // NDISSupportCategory -> NDISRegistrationGroup -> NDISSupportItem -> NDISSupportItemPrice, then an Estimation
    // with one line snapshotting that price, then a Pending EstimationExportEntity pointing at it.
    // Natural keys are randomized so this test is safe to run alongside the real-catalogue import
    // test and any other test in the shared, never-reset FunctionTest database.
    private async Task<FixtureIds> CreatePendingExportAsync()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var categoryNumber = Random.Shared.Next(80_000_000, 89_999_999);
        var groupNumber = $"RG{suffix}";
        var itemNumber = $"DIRECT_{suffix}";
        var categoryName = $"Direct Test Category {suffix}";
        var itemName = $"Direct Test Item {suffix}";

        using var scope = _fx.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<ICmsUnitOfWork<ConsumerIdentityEntity>>();

        var category = new NDISSupportCategoryEntity
        {
            SupportCategoryNumber = categoryNumber,
            SupportCategoryName = categoryName,
            SupportCategoryNamePace = categoryName
        };
        await unitOfWork.NDISSupportCategoryRepository.AddAsync(category);

        var group = new NDISRegistrationGroupEntity
        {
            RegistrationGroupNumber = groupNumber,
            RegistrationGroupName = "Direct Test Group"
        };
        await unitOfWork.NDISRegistrationGroupRepository.AddAsync(group);
        await unitOfWork.SaveChangesAsync();

        var item = new NDISSupportItemEntity
        {
            SupportItemNumber = itemNumber,
            SupportItemName = itemName,
            NDISRegistrationGroupId = group.Id,
            NDISSupportCategoryId = category.Id,
            Unit = NDISSupportUnit.H,
            RequiresQuote = false,
            StartDate = DateTime.UtcNow.Date,
            EndDate = DateTime.UtcNow.Date.AddYears(1),
            Type = "Standard",
            CatalogueStatus = NDISSupportCatalogueStatus.Current
        };
        await unitOfWork.NDISSupportItemRepository.AddAsync(item);
        await unitOfWork.SaveChangesAsync();

        var price = new NDISSupportItemPriceEntity
        {
            NDISSupportItemId = item.Id,
            Jurisdiction = NDISSupportJurisdiction.NSW,
            PriceLimit = 100.00m
        };
        await unitOfWork.NDISSupportItemPriceRepository.AddAsync(price);
        await unitOfWork.SaveChangesAsync();

        var consumerId = Guid.NewGuid();
        var estimation = new EstimationEntity
        {
            OwnerId = consumerId,
            OwnerFullName = "Direct Test Consumer",
            OwnerEmail = "direct-test@example.com"
        };
        estimation.EstimationSupportItemPrices.Add(new EstimationSupportItemPriceEntity
        {
            LiveNDISSupportItemPriceId = price.Id,
            NDISSupportItemId = item.Id,
            SupportItemNumber = itemNumber,
            Jurisdiction = NDISSupportJurisdiction.NSW,
            PriceLimit = 100.00m,
            Quantity = 2,
            Subtotal = 200.00m
        });
        await unitOfWork.EstimationRepository.AddAsync(estimation);
        await unitOfWork.SaveChangesAsync();

        var export = new EstimationExportEntity
        {
            EstimationId = estimation.Id
        };
        await unitOfWork.EstimationExportRepository.AddAsync(export);
        await unitOfWork.SaveChangesAsync();

        return new FixtureIds(export.Id, estimation.Id, consumerId, price.Id, item.Id, group.Id, category.Id);
    }

    // Soft-deletes (RemoveAsync -- IsDeleted=true, filtered out of Query globally) everything
    // CreatePendingExportAsync created, in an order that never trips a Restrict FK: the
    // Estimation's line item references the price (Restrict), so the estimation goes first.
    private async Task CleanupAsync(FixtureIds ids)
    {
        using var scope = _fx.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<ICmsUnitOfWork<ConsumerIdentityEntity>>();

        var estimation = await unitOfWork.EstimationRepository.Query.SingleAsync(e => e.Id == ids.EstimationId);
        await unitOfWork.EstimationRepository.RemoveAsync(estimation);

        var price = await unitOfWork.NDISSupportItemPriceRepository.Query.SingleAsync(p => p.Id == ids.NDISSupportItemPriceId);
        await unitOfWork.NDISSupportItemPriceRepository.RemoveAsync(price);

        var item = await unitOfWork.NDISSupportItemRepository.Query.SingleAsync(i => i.Id == ids.NDISSupportItemId);
        await unitOfWork.NDISSupportItemRepository.RemoveAsync(item);

        var group = await unitOfWork.NDISRegistrationGroupRepository.Query.SingleAsync(g => g.Id == ids.NDISRegistrationGroupId);
        await unitOfWork.NDISRegistrationGroupRepository.RemoveAsync(group);

        var category = await unitOfWork.NDISSupportCategoryRepository.Query.SingleAsync(c => c.Id == ids.NDISSupportCategoryId);
        await unitOfWork.NDISSupportCategoryRepository.RemoveAsync(category);

        await unitOfWork.SaveChangesAsync();
    }

    private sealed record FixtureIds(
        Guid ExportId,
        Guid EstimationId,
        Guid ConsumerId,
        Guid NDISSupportItemPriceId,
        Guid NDISSupportItemId,
        Guid NDISRegistrationGroupId,
        Guid NDISSupportCategoryId);
}
