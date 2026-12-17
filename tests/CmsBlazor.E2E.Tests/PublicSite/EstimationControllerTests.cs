using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CmsBlazor.E2E.Tests.BackOffice;
using CmsBlazor.E2E.Tests.Infrastructure;
using Xunit;
using static CmsBlazor.E2E.Tests.Infrastructure.HttpRequestExtensions;

namespace CmsBlazor.E2E.Tests.PublicSite;

[Collection("E2E")]
public sealed class EstimationControllerTests
{
    private readonly E2EFixture _fx;

    public EstimationControllerTests(E2EFixture fixture)
    {
        _fx = fixture;
    }

    [Fact]
    public async Task Store_list_get_favourite_and_alias_round_trip_succeeds()
    {
        var (categoryId, groupId, itemId, price) = await CreatePublishedNDISSupportItemPriceAsync(123.45m);

        try
        {
            using var storeResponse = await SendConsumerAsync(HttpMethod.Post, "/api/estimation/v1", new object[]
            {
                new { liveNDISSupportItemPriceId = price.Id, quantity = 2 }
            });
            Assert.Equal(HttpStatusCode.OK, storeResponse.StatusCode);
            var created = await ReadDataAsync<EstimationDto>(storeResponse);
            Assert.False(created.IsFavourite);
            Assert.Null(created.AliasName);
            var line = Assert.Single(created.Items);
            Assert.Equal(price.SupportItemNumber, line.SupportItemNumber);
            Assert.Equal(2, line.Quantity);
            Assert.Equal(246.90m, line.Subtotal);

            using var listResponse = await SendConsumerAsync(HttpMethod.Get, "/api/estimation/v1");
            Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
            var list = await listResponse.Content.ReadFromJsonAsync<PaginatedApiResponse<EstimationDto>>(JsonDefaults.Options);
            Assert.NotNull(list);
            Assert.Contains(list!.Data!.Items, e => e.Id == created.Id);

            using var getResponse = await SendConsumerAsync(HttpMethod.Get, $"/api/estimation/v1/{created.Id}");
            Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
            var fetched = await ReadDataAsync<EstimationDto>(getResponse);
            Assert.Equal(created.Id, fetched.Id);

            using var favouriteResponse = await SendConsumerAsync(HttpMethod.Put, $"/api/estimation/v1/{created.Id}/favourite", new { isFavourite = true });
            Assert.Equal(HttpStatusCode.OK, favouriteResponse.StatusCode);
            var favourited = await ReadDataAsync<EstimationDto>(favouriteResponse);
            Assert.True(favourited.IsFavourite);

            using var favouritesOnlyResponse = await SendConsumerAsync(HttpMethod.Get, "/api/estimation/v1?isFavourite=true");
            Assert.Equal(HttpStatusCode.OK, favouritesOnlyResponse.StatusCode);
            var favouritesOnly = await favouritesOnlyResponse.Content.ReadFromJsonAsync<PaginatedApiResponse<EstimationDto>>(JsonDefaults.Options);
            Assert.Contains(favouritesOnly!.Data!.Items, e => e.Id == created.Id);

            using var aliasResponse = await SendConsumerAsync(HttpMethod.Put, $"/api/estimation/v1/{created.Id}/alias", new { aliasName = "Mum's NDIS plan" });
            Assert.Equal(HttpStatusCode.OK, aliasResponse.StatusCode);
            var aliased = await ReadDataAsync<EstimationDto>(aliasResponse);
            Assert.Equal("Mum's NDIS plan", aliased.AliasName);

            // Whitespace clears it back to null rather than storing an empty/blank string.
            using var clearAliasResponse = await SendConsumerAsync(HttpMethod.Put, $"/api/estimation/v1/{created.Id}/alias", new { aliasName = "   " });
            Assert.Equal(HttpStatusCode.OK, clearAliasResponse.StatusCode);
            var clearedAlias = await ReadDataAsync<EstimationDto>(clearAliasResponse);
            Assert.Null(clearedAlias.AliasName);
        }
        finally
        {
            // Estimations have no delete endpoint (consumers may not delete their own estimates,
            // see EstimationController) -- the row created here simply outlives the test, torn down
            // with the rest of this run's throwaway database.
            await DeleteNDISSupportItemPriceChainAsync(categoryId, groupId, itemId);
        }
    }

    // GetMyEstimationsQueryHandler filters entirely server-side now (see SearchCriteriaEstimationRequest)
    // so the WebUI's My Estimates page can page/filter without fetching every owned/assigned
    // estimation up front -- one round trip per filter, each asserting a match and a miss.
    [Fact]
    public async Task GetMyEstimations_filters_by_alias_name_jurisdiction_category_and_invited_email()
    {
        var (categoryId, groupId, itemId, price) = await CreatePublishedNDISSupportItemPriceAsync(99.00m);

        using var storeResponse = await SendConsumerAsync(HttpMethod.Post, "/api/estimation/v1", new object[]
        {
            new { liveNDISSupportItemPriceId = price.Id, quantity = 1 }
        });
        var created = await ReadDataAsync<EstimationDto>(storeResponse);

        try
        {
            using var aliasResponse = await SendConsumerAsync(HttpMethod.Put, $"/api/estimation/v1/{created.Id}/alias", new { aliasName = "E2E Filter Target" });
            Assert.Equal(HttpStatusCode.OK, aliasResponse.StatusCode);

            var assigneeEmail = $"e2e-filter-invited-{Guid.NewGuid():N}@example.com";
            using var assignResponse = await SendConsumerAsync(HttpMethod.Post, $"/api/estimation/v1/{created.Id}/shared-consumers", new { consumerEmail = assigneeEmail });
            Assert.Equal(HttpStatusCode.OK, assignResponse.StatusCode);

            // AliasName -- substring match.
            Assert.Contains(created.Id, await IdsMatchingAsync($"aliasName={Uri.EscapeDataString("Filter Target")}"));
            Assert.DoesNotContain(created.Id, await IdsMatchingAsync("aliasName=NoSuchAlias"));

            // Jurisdiction -- CreatePublishedNDISSupportItemPriceAsync always prices its item for NSW.
            Assert.Contains(created.Id, await IdsMatchingAsync("jurisdiction=NSW"));
            Assert.DoesNotContain(created.Id, await IdsMatchingAsync("jurisdiction=VIC"));

            // SupportCategoryNumber -- matches the (randomly numbered) category created for this
            // estimation's only line, not an unrelated one.
            Assert.Contains(created.Id, await IdsMatchingAsync($"supportCategoryNumber={price.SupportCategoryNumber}"));
            Assert.DoesNotContain(created.Id, await IdsMatchingAsync($"supportCategoryNumber={price.SupportCategoryNumber + 1}"));

            // InvitedEmail -- substring match against an assigned consumer's email (including a
            // still-pending invite, which this one isn't, but the predicate doesn't distinguish).
            Assert.Contains(created.Id, await IdsMatchingAsync($"invitedEmail={Uri.EscapeDataString(assigneeEmail)}"));
            Assert.DoesNotContain(created.Id, await IdsMatchingAsync("invitedEmail=nobody-invited-here@example.com"));
        }
        finally
        {
            await DeleteNDISSupportItemPriceChainAsync(categoryId, groupId, itemId);
        }

        async Task<List<Guid>> IdsMatchingAsync(string queryString)
        {
            using var response = await SendConsumerAsync(HttpMethod.Get, $"/api/estimation/v1?{queryString}");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var list = await response.Content.ReadFromJsonAsync<PaginatedApiResponse<EstimationDto>>(JsonDefaults.Options);
            return list!.Data!.Items.Select(e => e.Id).ToList();
        }
    }

    [Fact]
    public async Task StoreEstimation_with_a_zero_quantity_line_is_rejected()
    {
        var (categoryId, groupId, itemId, price) = await CreatePublishedNDISSupportItemPriceAsync(50.00m);

        try
        {
            using var storeResponse = await SendConsumerAsync(HttpMethod.Post, "/api/estimation/v1", new object[]
            {
                new { liveNDISSupportItemPriceId = price.Id, quantity = 0 }
            });
            Assert.Equal(HttpStatusCode.BadRequest, storeResponse.StatusCode);
        }
        finally
        {
            await DeleteNDISSupportItemPriceChainAsync(categoryId, groupId, itemId);
        }
    }

    [Fact]
    public async Task StoreEstimation_allows_a_consumer_to_own_more_than_one()
    {
        var (categoryId, groupId, itemId, price) = await CreatePublishedNDISSupportItemPriceAsync(40.00m);

        try
        {
            var (_, consumerToken) = await RegisterAndLoginConsumerAsync();

            using var firstRequest = NewAuthorizedRequest(HttpMethod.Post, "/api/estimation/v1", consumerToken);
            firstRequest.Content = JsonContent.Create(
                new object[] { new { liveNDISSupportItemPriceId = price.Id, quantity = 1 } }, options: JsonDefaults.Options);
            using var firstResponse = await _fx.PublicSiteApi.SendAsync(firstRequest);
            Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

            using var secondRequest = NewAuthorizedRequest(HttpMethod.Post, "/api/estimation/v1", consumerToken);
            secondRequest.Content = JsonContent.Create(
                new object[] { new { liveNDISSupportItemPriceId = price.Id, quantity = 1 } }, options: JsonDefaults.Options);
            using var secondResponse = await _fx.PublicSiteApi.SendAsync(secondRequest);
            Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);
        }
        finally
        {
            await DeleteNDISSupportItemPriceChainAsync(categoryId, groupId, itemId);
        }
    }

    [Fact]
    public async Task GetEstimationById_for_another_consumers_estimation_returns_not_found()
    {
        var (categoryId, groupId, itemId, price) = await CreatePublishedNDISSupportItemPriceAsync(75.00m);

        try
        {
            using var storeResponse = await SendConsumerAsync(HttpMethod.Post, "/api/estimation/v1", new object[]
            {
                new { liveNDISSupportItemPriceId = price.Id, quantity = 1 }
            });
            var created = await ReadDataAsync<EstimationDto>(storeResponse);

            var (_, otherConsumerToken) = await RegisterAndLoginConsumerAsync();

            using var crossOwnerRequest = NewAuthorizedRequest(HttpMethod.Get, $"/api/estimation/v1/{created.Id}", otherConsumerToken);
            using var crossOwnerResponse = await _fx.PublicSiteApi.SendAsync(crossOwnerRequest);
            Assert.Equal(HttpStatusCode.NotFound, crossOwnerResponse.StatusCode);
        }
        finally
        {
            await DeleteNDISSupportItemPriceChainAsync(categoryId, groupId, itemId);
        }
    }

    [Fact]
    public async Task ExportEstimation_starts_pending_and_download_before_completion_is_not_found()
    {
        var (categoryId, groupId, itemId, price) = await CreatePublishedNDISSupportItemPriceAsync(88.00m);

        using var storeResponse = await SendConsumerAsync(HttpMethod.Post, "/api/estimation/v1", new object[]
        {
            new { liveNDISSupportItemPriceId = price.Id, quantity = 1 }
        });
        var created = await ReadDataAsync<EstimationDto>(storeResponse);

        try
        {
            // The handler creates the export row (Pending) and enqueues the Hangfire job only
            // after its own transaction commits -- the row this returns is always the freshly
            // created Pending one, never a completed render, no matter how fast the job server is.
            using var exportResponse = await SendConsumerAsync(HttpMethod.Post, $"/api/estimation/v1/{created.Id}/export");
            Assert.Equal(HttpStatusCode.OK, exportResponse.StatusCode);
            var export = await ReadDataAsync<EstimationExportDto>(exportResponse);
            Assert.Equal(created.Id, export.EstimationId);
            Assert.NotEqual("Completed", export.Status);
            Assert.NotEqual("Failed", export.Status);

            using var getExportResponse = await SendConsumerAsync(HttpMethod.Get, $"/api/estimation/v1/{created.Id}/export");
            Assert.Equal(HttpStatusCode.OK, getExportResponse.StatusCode);
            var fetchedExport = await ReadDataAsync<EstimationExportDto>(getExportResponse);
            Assert.Equal(export.Id, fetchedExport.Id);

            using var downloadResponse = await SendConsumerAsync(HttpMethod.Get, $"/api/estimation/v1/{created.Id}/export/download");
            Assert.Equal(HttpStatusCode.NotFound, downloadResponse.StatusCode);

            // Export is a get-or-create keyed by EstimationId (unique index) -- calling it again
            // must return the same row, never enqueue a second job.
            using var secondExportResponse = await SendConsumerAsync(HttpMethod.Post, $"/api/estimation/v1/{created.Id}/export");
            var secondExport = await ReadDataAsync<EstimationExportDto>(secondExportResponse);
            Assert.Equal(export.Id, secondExport.Id);
        }
        finally
        {
            await DeleteNDISSupportItemPriceChainAsync(categoryId, groupId, itemId);
        }
    }

    [Fact]
    public async Task RegenerateEstimationExport_is_owner_only_and_guards_against_an_in_progress_export()
    {
        var (categoryId, groupId, itemId, price) = await CreatePublishedNDISSupportItemPriceAsync(72.00m);

        using var storeResponse = await SendConsumerAsync(HttpMethod.Post, "/api/estimation/v1", new object[]
        {
            new { liveNDISSupportItemPriceId = price.Id, quantity = 1 }
        });
        var created = await ReadDataAsync<EstimationDto>(storeResponse);

        try
        {
            // Nothing to regenerate yet -- RegenerateEstimationExport is a separate, explicit
            // action from the get-or-create ExportEstimation above, not a fallback that creates one.
            using var regenerateBeforeExportResponse = await SendConsumerAsync(HttpMethod.Post, $"/api/estimation/v1/{created.Id}/export/regenerate");
            Assert.False(regenerateBeforeExportResponse.IsSuccessStatusCode);

            // The handler creates the export row (Pending) and enqueues the Hangfire job only
            // after its own transaction commits -- reliably still Pending/Processing immediately
            // after this call, no matter how fast the job server is (see the sibling Export fact).
            using var exportResponse = await SendConsumerAsync(HttpMethod.Post, $"/api/estimation/v1/{created.Id}/export");
            var export = await ReadDataAsync<EstimationExportDto>(exportResponse);
            Assert.NotEqual("Completed", export.Status);
            Assert.NotEqual("Failed", export.Status);

            // An export is already in flight for this row -- regenerate must refuse to reset/
            // re-enqueue it out from under the running job.
            using var regenerateWhilePendingResponse = await SendConsumerAsync(HttpMethod.Post, $"/api/estimation/v1/{created.Id}/export/regenerate");
            Assert.False(regenerateWhilePendingResponse.IsSuccessStatusCode);

            // Owner-only -- unlike export/download, an assigned (view-only) consumer may not
            // regenerate someone else's export.
            var (assigneeEmail, assigneeToken) = await RegisterAndLoginConsumerAsync();
            using var assignResponse = await SendConsumerAsync(HttpMethod.Post, $"/api/estimation/v1/{created.Id}/shared-consumers", new { consumerEmail = assigneeEmail });
            Assert.Equal(HttpStatusCode.OK, assignResponse.StatusCode);

            using var assigneeRegenerateRequest = NewAuthorizedRequest(HttpMethod.Post, $"/api/estimation/v1/{created.Id}/export/regenerate", assigneeToken);
            using var assigneeRegenerateResponse = await _fx.PublicSiteApi.SendAsync(assigneeRegenerateRequest);
            Assert.Equal(HttpStatusCode.NotFound, assigneeRegenerateResponse.StatusCode);
        }
        finally
        {
            await DeleteNDISSupportItemPriceChainAsync(categoryId, groupId, itemId);
        }
    }

    [Fact]
    public async Task ShareConsumer_grants_the_assigned_consumer_visibility_and_remove_revokes_it()
    {
        var (categoryId, groupId, itemId, price) = await CreatePublishedNDISSupportItemPriceAsync(60.00m);

        using var storeResponse = await SendConsumerAsync(HttpMethod.Post, "/api/estimation/v1", new object[]
        {
            new { liveNDISSupportItemPriceId = price.Id, quantity = 1 }
        });
        var created = await ReadDataAsync<EstimationDto>(storeResponse);

        try
        {
            var (assigneeEmail, assigneeToken) = await RegisterAndLoginConsumerAsync();

            using var assignResponse = await SendConsumerAsync(HttpMethod.Post, $"/api/estimation/v1/{created.Id}/shared-consumers", new { consumerEmail = assigneeEmail });
            Assert.Equal(HttpStatusCode.OK, assignResponse.StatusCode);
            var afterAssign = await ReadDataAsync<EstimationDto>(assignResponse);
            var assignedEntry = Assert.Single(afterAssign.SharedConsumers);
            Assert.Equal(assigneeEmail, assignedEntry.ConsumerEmail);
            // Regression check: assigning a consumer must not drop the estimation's own line items
            // from the response (missed Include(e => e.EstimationSupportItemPrices) once did).
            Assert.Single(afterAssign.Items);

            // The assigned consumer has never touched this estimation before -- assigning them is
            // what makes it visible at all (view-only, not the owner).
            using var assigneeGetRequest = NewAuthorizedRequest(HttpMethod.Get, $"/api/estimation/v1/{created.Id}", assigneeToken);
            using var assigneeGetResponse = await _fx.PublicSiteApi.SendAsync(assigneeGetRequest);
            Assert.Equal(HttpStatusCode.OK, assigneeGetResponse.StatusCode);
            var assigneeView = await ReadDataAsync<EstimationDto>(assigneeGetResponse);
            Assert.False(assigneeView.IsOwner);

            using var removeResponse = await SendConsumerAsync(HttpMethod.Delete, $"/api/estimation/v1/{created.Id}/shared-consumers/{assignedEntry.Id}");
            Assert.Equal(HttpStatusCode.OK, removeResponse.StatusCode);
            var afterRemove = await ReadDataAsync<EstimationDto>(removeResponse);
            Assert.Empty(afterRemove.SharedConsumers);
            Assert.Single(afterRemove.Items);

            // Revoked immediately -- same NotFound-not-Forbidden as any other estimation the caller
            // can no longer see.
            using var assigneeGetAfterRemoveRequest = NewAuthorizedRequest(HttpMethod.Get, $"/api/estimation/v1/{created.Id}", assigneeToken);
            using var assigneeGetAfterRemoveResponse = await _fx.PublicSiteApi.SendAsync(assigneeGetAfterRemoveRequest);
            Assert.Equal(HttpStatusCode.NotFound, assigneeGetAfterRemoveResponse.StatusCode);
        }
        finally
        {
            await DeleteNDISSupportItemPriceChainAsync(categoryId, groupId, itemId);
        }
    }

    [Fact]
    public async Task ShareConsumer_with_an_unregistered_email_creates_a_pending_invite()
    {
        // ShareConsumer no longer requires the target to already have an account -- an
        // unregistered email gets a pending invite (ConsumerId null) instead of being rejected.
        // It no longer emails anything by itself either -- InviteSharedConsumer (see the facts
        // below) is the owner's separate, explicit send/resend action. See
        // EstimationSharedConsumerEntity's comment.
        var (categoryId, groupId, itemId, price) = await CreatePublishedNDISSupportItemPriceAsync(60.00m);

        using var storeResponse = await SendConsumerAsync(HttpMethod.Post, "/api/estimation/v1", new object[]
        {
            new { liveNDISSupportItemPriceId = price.Id, quantity = 1 }
        });
        var created = await ReadDataAsync<EstimationDto>(storeResponse);

        try
        {
            var unregisteredEmail = $"e2e-never-registered-{Guid.NewGuid():N}@example.com";

            using var assignResponse = await SendConsumerAsync(HttpMethod.Post, $"/api/estimation/v1/{created.Id}/shared-consumers", new { consumerEmail = unregisteredEmail });
            Assert.Equal(HttpStatusCode.OK, assignResponse.StatusCode);
            var afterAssign = await ReadDataAsync<EstimationDto>(assignResponse);
            var pending = Assert.Single(afterAssign.SharedConsumers);
            Assert.Equal(unregisteredEmail, pending.ConsumerEmail);
            Assert.True(pending.IsPending);
            Assert.Null(pending.ConsumerId);
            // Regression check: assigning alone must not send/stamp an invite -- that's
            // InviteSharedConsumer's job now, see the facts below.
            Assert.Null(pending.InvitedDate);
            Assert.Single(afterAssign.Items);

            // Assigning the SAME unregistered email again is still a duplicate -- covers the
            // email-based (not ConsumerId-based) uniqueness check now that ConsumerId is null.
            using var duplicateResponse = await SendConsumerAsync(HttpMethod.Post, $"/api/estimation/v1/{created.Id}/shared-consumers", new { consumerEmail = unregisteredEmail });
            Assert.Equal(HttpStatusCode.BadRequest, duplicateResponse.StatusCode);
        }
        finally
        {
            await DeleteNDISSupportItemPriceChainAsync(categoryId, groupId, itemId);
        }
    }

    [Fact]
    public async Task InviteSharedConsumer_sends_and_resends_the_invite_for_a_pending_row()
    {
        var (categoryId, groupId, itemId, price) = await CreatePublishedNDISSupportItemPriceAsync(60.00m);

        using var storeResponse = await SendConsumerAsync(HttpMethod.Post, "/api/estimation/v1", new object[]
        {
            new { liveNDISSupportItemPriceId = price.Id, quantity = 1 }
        });
        var created = await ReadDataAsync<EstimationDto>(storeResponse);

        try
        {
            var unregisteredEmail = $"e2e-invite-me-{Guid.NewGuid():N}@example.com";
            using var assignResponse = await SendConsumerAsync(HttpMethod.Post, $"/api/estimation/v1/{created.Id}/shared-consumers", new { consumerEmail = unregisteredEmail });
            var pending = Assert.Single((await ReadDataAsync<EstimationDto>(assignResponse)).SharedConsumers);

            using var inviteResponse = await SendConsumerAsync(HttpMethod.Post, $"/api/estimation/v1/{created.Id}/shared-consumers/{pending.Id}/invite");
            Assert.Equal(HttpStatusCode.OK, inviteResponse.StatusCode);
            var afterInvite = await ReadDataAsync<EstimationDto>(inviteResponse);
            var invited = Assert.Single(afterInvite.SharedConsumers);
            Assert.NotNull(invited.InvitedDate);
            var firstInvitedDate = invited.InvitedDate!.Value;

            // Repeatable by design -- the owner can resend if the first email was lost, same call,
            // same 200, InvitedDate just moves forward.
            using var resendResponse = await SendConsumerAsync(HttpMethod.Post, $"/api/estimation/v1/{created.Id}/shared-consumers/{pending.Id}/invite");
            Assert.Equal(HttpStatusCode.OK, resendResponse.StatusCode);
            var afterResend = await ReadDataAsync<EstimationDto>(resendResponse);
            Assert.True(Assert.Single(afterResend.SharedConsumers).InvitedDate >= firstInvitedDate);
        }
        finally
        {
            await DeleteNDISSupportItemPriceChainAsync(categoryId, groupId, itemId);
        }
    }

    [Fact]
    public async Task InviteSharedConsumer_on_an_already_joined_consumer_is_rejected()
    {
        // ShareConsumer with an email that already has an account resolves ConsumerId
        // immediately -- there's nothing left to invite, so this must be rejected rather than
        // silently emailing a register link to someone who's already in.
        var (categoryId, groupId, itemId, price) = await CreatePublishedNDISSupportItemPriceAsync(60.00m);

        using var storeResponse = await SendConsumerAsync(HttpMethod.Post, "/api/estimation/v1", new object[]
        {
            new { liveNDISSupportItemPriceId = price.Id, quantity = 1 }
        });
        var created = await ReadDataAsync<EstimationDto>(storeResponse);

        try
        {
            var (assigneeEmail, _) = await RegisterAndLoginConsumerAsync();
            using var assignResponse = await SendConsumerAsync(HttpMethod.Post, $"/api/estimation/v1/{created.Id}/shared-consumers", new { consumerEmail = assigneeEmail });
            var assigned = Assert.Single((await ReadDataAsync<EstimationDto>(assignResponse)).SharedConsumers);
            Assert.False(assigned.IsPending);

            using var inviteResponse = await SendConsumerAsync(HttpMethod.Post, $"/api/estimation/v1/{created.Id}/shared-consumers/{assigned.Id}/invite");
            Assert.Equal(HttpStatusCode.BadRequest, inviteResponse.StatusCode);
        }
        finally
        {
            await DeleteNDISSupportItemPriceChainAsync(categoryId, groupId, itemId);
        }
    }

    [Fact]
    public async Task ShareConsumer_pending_invite_resolves_once_the_email_registers_and_views_it()
    {
        var (categoryId, groupId, itemId, price) = await CreatePublishedNDISSupportItemPriceAsync(60.00m);

        using var storeResponse = await SendConsumerAsync(HttpMethod.Post, "/api/estimation/v1", new object[]
        {
            new { liveNDISSupportItemPriceId = price.Id, quantity = 1 }
        });
        var created = await ReadDataAsync<EstimationDto>(storeResponse);

        try
        {
            var invitedEmail = $"e2e-invited-{Guid.NewGuid():N}@example.com";

            using var assignResponse = await SendConsumerAsync(HttpMethod.Post, $"/api/estimation/v1/{created.Id}/shared-consumers", new { consumerEmail = invitedEmail });
            Assert.Equal(HttpStatusCode.OK, assignResponse.StatusCode);

            // Registering with the exact invited email is what makes the pending row resolvable --
            // GetMyEstimationsQueryHandler/GetEstimationByIdQueryHandler match a pending row by
            // email until then.
            var (_, invitedToken) = await RegisterAndLoginConsumerAsync(invitedEmail);

            using var listRequest = NewAuthorizedRequest(HttpMethod.Get, "/api/estimation/v1", invitedToken);
            using var listResponse = await _fx.PublicSiteApi.SendAsync(listRequest);
            Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
            var list = await listResponse.Content.ReadFromJsonAsync<PaginatedApiResponse<EstimationDto>>(JsonDefaults.Options);
            Assert.Contains(list!.Data!.Items, e => e.Id == created.Id);

            // Viewing the estimation directly is what backfills ConsumerId/ConsumerFullName --
            // see GetEstimationByIdQueryHandler.ResolvePendingSharingAsync.
            using var getRequest = NewAuthorizedRequest(HttpMethod.Get, $"/api/estimation/v1/{created.Id}", invitedToken);
            using var getResponse = await _fx.PublicSiteApi.SendAsync(getRequest);
            Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
            var invitedView = await ReadDataAsync<EstimationDto>(getResponse);
            Assert.False(invitedView.IsOwner);

            using var ownerGetResponse = await SendConsumerAsync(HttpMethod.Get, $"/api/estimation/v1/{created.Id}");
            var ownerView = await ReadDataAsync<EstimationDto>(ownerGetResponse);
            var resolved = Assert.Single(ownerView.SharedConsumers);
            Assert.False(resolved.IsPending);
            Assert.NotNull(resolved.ConsumerId);
            Assert.Equal(invitedEmail, resolved.ConsumerEmail);
            Assert.NotEmpty(resolved.ConsumerFullName);
        }
        finally
        {
            await DeleteNDISSupportItemPriceChainAsync(categoryId, groupId, itemId);
        }
    }

    // ── Shared plumbing ────────────────────────────────────────────────────

    // Builds a real NDISSupportCategory -> NDISRegistrationGroup -> NDISSupportItem -> NDISSupportItemPrice chain
    // via BackOffice.WebApi (the admin/publish side), matching the pattern in
    // NDISSupportItemPricesControllerTests / PublicSite.NDISSupportItemsControllerTests -- Estimation
    // itself is a PublicSite feature, but the catalogue it estimates from is edited on BackOffice.
    private async Task<(Guid CategoryId, Guid GroupId, Guid ItemId, NDISSupportItemPriceDto Price)> CreatePublishedNDISSupportItemPriceAsync(decimal priceLimit)
    {
        var categoryNumber = Random.Shared.Next(100_000, 999_999);
        using var categoryResponse = await SendAdminAsync(HttpMethod.Post, "/api/ndissupportcategories/v1", new
        {
            supportCategoryNumber = categoryNumber,
            supportCategoryName = "E2E Estimation Category",
            supportCategoryNamePace = "E2E Estimation Category"
        });
        var category = await ReadDataAsync<IdDto>(categoryResponse);

        var groupNumber = $"EE{Random.Shared.Next(1000, 9999)}";
        using var groupResponse = await SendAdminAsync(HttpMethod.Post, "/api/ndisregistrationgroups/v1", new
        {
            registrationGroupNumber = groupNumber,
            registrationGroupName = "E2E Estimation Group"
        });
        var group = await ReadDataAsync<IdDto>(groupResponse);

        var itemNumber = $"E2E_EST_{Random.Shared.Next(100000, 999999)}";
        using var itemResponse = await SendAdminAsync(HttpMethod.Post, "/api/ndissupportitems/v1", new
        {
            supportItemNumber = itemNumber,
            supportItemName = "E2E Estimation Item",
            ndisRegistrationGroupId = group.Id,
            ndisSupportCategoryId = category.Id,
            unit = "H",
            requiresQuote = false,
            startDate = "2024-07-01T00:00:00Z",
            endDate = "2025-06-30T00:00:00Z",
            type = "Standard",
            catalogueStatus = "Current"
        });
        var item = await ReadDataAsync<IdDto>(itemResponse);

        using var priceResponse = await SendAdminAsync(HttpMethod.Post, "/api/ndissupportitemprices/v1", new
        {
            ndisSupportItemId = item.Id,
            jurisdiction = "NSW",
            priceLimit
        });
        var price = await ReadDataAsync<NDISSupportItemPriceDto>(priceResponse);
        price.SupportItemNumber = itemNumber;
        price.SupportCategoryNumber = categoryNumber;

        return (category.Id, group.Id, item.Id, price);
    }

    private async Task DeleteNDISSupportItemPriceChainAsync(Guid categoryId, Guid groupId, Guid itemId)
    {
        await SendAdminAsync(HttpMethod.Delete, $"/api/ndissupportitems/v1/{itemId}");
        await SendAdminAsync(HttpMethod.Delete, $"/api/ndisregistrationgroups/v1/{groupId}");
        await SendAdminAsync(HttpMethod.Delete, $"/api/ndissupportcategories/v1/{categoryId}");
    }

    // ── Estimations are bought with credits ───────────────────────────────

    [Fact]
    public async Task Creating_an_estimation_charges_the_current_price_and_records_the_purchase()
    {
        var (categoryId, groupId, itemId, price) = await CreatePublishedNDISSupportItemPriceAsync(40.00m);
        var (consumerId, _, token) = await _fx.RegisterAndLoginConsumerAsync(credits: 100m);

        try
        {
            using var priceResponse = await SendAsConsumerAsync(token, HttpMethod.Get, "/api/products/v1/estimation");
            Assert.Equal(HttpStatusCode.OK, priceResponse.StatusCode);
            var estimationPrice = await ReadDataAsync<EstimationPriceDto>(priceResponse);
            var cost = estimationPrice.Amount;
            Assert.True(cost > 0m);
            Assert.Equal("CREDIT", estimationPrice.CurrencyCode);
            Assert.Equal("EACH", estimationPrice.UnitTypeCode);

            using var storeResponse = await SendAsConsumerAsync(token, HttpMethod.Post, "/api/estimation/v1", new object[]
            {
                new { liveNDISSupportItemPriceId = price.Id, quantity = 1 }
            });
            Assert.Equal(HttpStatusCode.OK, storeResponse.StatusCode);
            var created = await ReadDataAsync<EstimationDto>(storeResponse);

            // The credits left the consumer...
            var credit = await GetMyCreditAsync(token);
            Assert.Equal(100m - cost, credit.Balance);
            Assert.Equal(0m, credit.Reserved);
            var outgoing = Assert.Single(await GetMyCreditHistoryAsync(token), h => h.TransactionType == "Outgoing");
            Assert.Equal(cost, outgoing.Amount);
            Assert.NotEqual(Guid.Empty, outgoing.TransactionId);

            // ...paid by ONE transaction that is the whole purchase record: Paid and Completed, from the
            // consumer to nobody (the credits are consumed), with a snapshot of what was bought and
            // at which price.
            using var productsResponse = await SendAdminAsync(HttpMethod.Get, "/api/products/v1?pageSize=500");
            var estimationProduct = Assert.Single((await PaginatedData<CatalogueProductDto>.ReadAsync(productsResponse)).Items, p => p.Code == "ESTIMATION");
            var defaultVariant = Assert.Single(estimationProduct.Variants, v => v.IsDefault);

            var transaction = Assert.Single(await GetTransactionsAsync(consumerId), t => t.TransactionType == "Paid");
            Assert.Equal(outgoing.TransactionId, transaction.Id);
            Assert.Equal("Completed", transaction.Status);
            Assert.Equal(cost, transaction.Amount);
            Assert.Equal(1m, transaction.Quantity);
            Assert.Equal("Consumer", transaction.FromPartyType);
            Assert.Equal(consumerId, transaction.FromPartyId);
            Assert.Null(transaction.ToPartyId);
            Assert.Null(transaction.ToPartyType);
            Assert.Null(transaction.PaymentMethodId);
            Assert.Equal("Estimation", transaction.ReferenceEntityType);
            Assert.Equal(created.Id, transaction.ReferenceEntityId);
            Assert.Equal("ESTIMATION", transaction.ProductCode);
            Assert.Equal(estimationProduct.Name, transaction.ProductName);
            Assert.Equal(cost, transaction.UnitPrice);
            // The DEFAULT variant, per Each, in credits.
            Assert.Equal("ESTIMATION", transaction.ProductTypeCode);
            Assert.Equal(defaultVariant.Code, transaction.VariantCode);
            Assert.Equal(defaultVariant.Name, transaction.VariantName);
            Assert.Equal("EACH", transaction.UnitTypeCode);
            Assert.Equal("CREDIT", transaction.CurrencyCode);

            // Being shared an estimation costs the recipient nothing -- only the owner pays.
            var (_, recipientEmail, recipientToken) = await _fx.RegisterAndLoginConsumerAsync(credits: 50m);
            using var shareResponse = await SendAsConsumerAsync(token, HttpMethod.Post, $"/api/estimation/v1/{created.Id}/shared-consumers", new { consumerEmail = recipientEmail });
            Assert.Equal(HttpStatusCode.OK, shareResponse.StatusCode);
            Assert.Equal(50m, (await GetMyCreditAsync(recipientToken)).Balance);
        }
        finally
        {
            await DeleteNDISSupportItemPriceChainAsync(categoryId, groupId, itemId);
        }
    }

    [Fact]
    public async Task Creating_an_estimation_without_enough_credits_is_refused_and_writes_nothing()
    {
        var (categoryId, groupId, itemId, price) = await CreatePublishedNDISSupportItemPriceAsync(41.00m);
        // Never funded: nothing available at all.
        var (consumerId, _, token) = await _fx.RegisterAndLoginConsumerAsync();

        try
        {
            using var storeResponse = await SendAsConsumerAsync(token, HttpMethod.Post, "/api/estimation/v1", new object[]
            {
                new { liveNDISSupportItemPriceId = price.Id, quantity = 1 }
            });
            Assert.Equal(HttpStatusCode.BadRequest, storeResponse.StatusCode);
            Assert.Contains("credits to create an estimation", await ReadMessageAsync(storeResponse));

            // No estimation, no transaction, no ledger row.
            using var listResponse = await SendAsConsumerAsync(token, HttpMethod.Get, "/api/estimation/v1");
            Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
            var page = await listResponse.Content.ReadFromJsonAsync<PaginatedApiResponse<EstimationDto>>(JsonDefaults.Options);
            Assert.Empty(page!.Data!.Items);

            Assert.Empty(await GetTransactionsAsync(consumerId));
            Assert.Empty(await GetMyCreditHistoryAsync(token));
        }
        finally
        {
            await DeleteNDISSupportItemPriceChainAsync(categoryId, groupId, itemId);
        }
    }

    // Changes the SEEDED Estimation product, which every estimation in the suite is charged by -- so
    // it always restores the product's active flag and its default variant's price, even when an
    // assertion fails.
    [Fact]
    public async Task A_new_price_applies_to_the_next_estimation_and_an_inactive_product_blocks_creating_one()
    {
        var (categoryId, groupId, itemId, price) = await CreatePublishedNDISSupportItemPriceAsync(42.00m);
        var (consumerId, _, token) = await _fx.RegisterAndLoginConsumerAsync(credits: 100m);

        using var productsResponse = await SendAdminAsync(HttpMethod.Get, "/api/products/v1?pageSize=500");
        var product = Assert.Single((await PaginatedData<CatalogueProductDto>.ReadAsync(productsResponse)).Items, p => p.Code == "ESTIMATION");
        var variant = Assert.Single(product.Variants, v => v.IsDefault);
        Assert.Equal("EACH", product.UnitTypeCode);
        var originalPrice = variant.PriceIn("CREDIT")!.Value;
        var pricesPath = $"/api/products/v1/{product.Id}/variants/{variant.Id}/prices";
        using var currenciesResponse = await SendAdminAsync(HttpMethod.Get, "/api/currencies/v1?pageSize=500");
        var currencies = (await PaginatedData<CatalogueCurrencyDto>.ReadAsync(currenciesResponse)).Items;
        var creditId = Assert.Single(currencies, c => c.IsInternal).Id;
        var audId = Assert.Single(currencies, c => c.Code == "AUD").Id;

        try
        {
            using var repriceResponse = await SendAdminAsync(HttpMethod.Post, pricesPath, new { currencyId = creditId, amount = 7.00m });
            Assert.Equal(HttpStatusCode.OK, repriceResponse.StatusCode);
            // A money price of its own changes nothing here: an estimation is always paid in credits.
            using var audPriceResponse = await SendAdminAsync(HttpMethod.Post, pricesPath, new { currencyId = audId, amount = 99.00m });
            Assert.Equal(HttpStatusCode.OK, audPriceResponse.StatusCode);

            using var priceResponse = await SendAsConsumerAsync(token, HttpMethod.Get, "/api/products/v1/estimation");
            var estimationPrice = await ReadDataAsync<EstimationPriceDto>(priceResponse);
            Assert.Equal(7.00m, estimationPrice.Amount);
            Assert.Equal("CREDIT", estimationPrice.CurrencyCode);

            using var storeResponse = await SendAsConsumerAsync(token, HttpMethod.Post, "/api/estimation/v1", new object[]
            {
                new { liveNDISSupportItemPriceId = price.Id, quantity = 1 }
            });
            Assert.Equal(HttpStatusCode.OK, storeResponse.StatusCode);
            Assert.Equal(93.00m, (await GetMyCreditAsync(token)).Balance);

            var purchase = Assert.Single(await GetTransactionsAsync(consumerId), t => t.TransactionType == "Paid");
            Assert.Equal(7.00m, purchase.Amount);
            Assert.Equal(7.00m, purchase.UnitPrice);

            // A snapshot, not a link: changing the price again leaves the recorded purchase alone.
            using var secondRepriceResponse = await SendAdminAsync(HttpMethod.Post, pricesPath, new { currencyId = creditId, amount = 8.00m });
            Assert.Equal(HttpStatusCode.OK, secondRepriceResponse.StatusCode);
            var unchanged = Assert.Single(await GetTransactionsAsync(consumerId), t => t.TransactionType == "Paid");
            Assert.Equal(7.00m, unchanged.UnitPrice);
            Assert.Equal(7.00m, unchanged.Amount);

            // Deactivated: the price disappears for consumers and creating an estimation is refused.
            using var deactivateResponse = await SendAdminAsync(HttpMethod.Put, $"/api/products/v1/{product.Id}", new
            {
                name = product.Name,
                description = product.Description,
                isActive = false
            });
            Assert.Equal(HttpStatusCode.OK, deactivateResponse.StatusCode);

            using var unavailablePriceResponse = await SendAsConsumerAsync(token, HttpMethod.Get, "/api/products/v1/estimation");
            Assert.Equal(HttpStatusCode.NotFound, unavailablePriceResponse.StatusCode);

            using var refusedResponse = await SendAsConsumerAsync(token, HttpMethod.Post, "/api/estimation/v1", new object[]
            {
                new { liveNDISSupportItemPriceId = price.Id, quantity = 1 }
            });
            Assert.Equal(HttpStatusCode.BadRequest, refusedResponse.StatusCode);
            Assert.Contains("not available", await ReadMessageAsync(refusedResponse));
            Assert.Equal(93.00m, (await GetMyCreditAsync(token)).Balance);
        }
        finally
        {
            using var reactivate = await SendAdminAsync(HttpMethod.Put, $"/api/products/v1/{product.Id}", new
            {
                name = product.Name,
                description = product.Description,
                isActive = true
            });
            using var restorePrice = await SendAdminAsync(HttpMethod.Post, pricesPath, new { currencyId = creditId, amount = originalPrice });
            using var stopAud = await SendAdminAsync(HttpMethod.Delete, $"{pricesPath}/{audId}");
            await DeleteNDISSupportItemPriceChainAsync(categoryId, groupId, itemId);
        }
    }

    private Task<HttpResponseMessage> SendAsConsumerAsync(string token, HttpMethod method, string path, object? body = null)
    {
        var request = NewAuthorizedRequest(method, path, token);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, options: JsonDefaults.Options);
        }
        return _fx.PublicSiteApi.SendAsync(request);
    }

    // Every transaction the consumer is a party to, as an admin sees them.
    private async Task<List<TransactionDto>> GetTransactionsAsync(Guid consumerId)
    {
        using var response = await SendAdminAsync(HttpMethod.Get, $"/api/transactions/v1?partyId={consumerId}&pageSize=500");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await PaginatedData<TransactionDto>.ReadAsync(response)).Items;
    }

    private async Task<MyCreditDto> GetMyCreditAsync(string token)
    {
        using var response = await SendAsConsumerAsync(token, HttpMethod.Get, "/api/credits/v1/mine");
        return await ReadDataAsync<MyCreditDto>(response);
    }

    private async Task<List<MyCreditHistoryDto>> GetMyCreditHistoryAsync(string token)
    {
        using var response = await SendAsConsumerAsync(token, HttpMethod.Get, "/api/credits/v1/mine/history?pageSize=500");
        return (await PaginatedData<MyCreditHistoryDto>.ReadAsync(response)).Items;
    }

    private static async Task<string> ReadMessageAsync(HttpResponseMessage response)
        => (await ApiProblem.ReadAsync(response)).Messages;

    private Task<(string Email, string Token)> RegisterAndLoginConsumerAsync()
        => RegisterAndLoginConsumerAsync($"e2e-estimation-{Guid.NewGuid():N}@example.com");

    // Funded, so each can create estimations of its own -- creating one costs credits.
    private async Task<(string Email, string Token)> RegisterAndLoginConsumerAsync(string email)
    {
        const string password = "E2ePassw0rd!";

        var consumerId = await _fx.RegisterConsumerViaEmailVerificationAsync(email, password: password, fullName: "Other E2E Consumer");
        await _fx.FundConsumerAsync(consumerId, 1_000m);

        using var loginRequest = new HttpRequestMessage(HttpMethod.Post, "/api/publicsite/auth/login")
        {
            Content = JsonContent.Create(new { email, password }, options: JsonDefaults.Options)
        };
        loginRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _fx.PartnerAccessToken);
        loginRequest.Headers.Add("X-Scope", "publicsite.auth.login");
        using var loginResponse = await _fx.IdentityApi.SendAsync(loginRequest);
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        var token = await loginResponse.Content.ReadFromJsonAsync<AuthTokenResponse>(JsonDefaults.Options);
        return (email, token!.AccessToken);
    }

    private Task<HttpResponseMessage> SendAdminAsync(HttpMethod method, string path, object? body = null)
    {
        var request = NewAuthorizedRequest(method, path, _fx.AdminAccessToken);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, options: JsonDefaults.Options);
        }
        return _fx.BackOfficeApi.SendAsync(request);
    }

    private Task<HttpResponseMessage> SendConsumerAsync(HttpMethod method, string path, object? body = null)
    {
        var request = NewAuthorizedRequest(method, path, _fx.ConsumerAccessToken);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, options: JsonDefaults.Options);
        }
        return _fx.PublicSiteApi.SendAsync(request);
    }

    private static async Task<T> ReadDataAsync<T>(HttpResponseMessage response)
    {
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<T>>(JsonDefaults.Options);
        if (body is null || body.Data is null)
        {
            throw new InvalidOperationException($"Response had no data. Status={response.StatusCode}");
        }
        return body.Data;
    }
}

internal sealed class NDISSupportItemPriceDto
{
    public Guid Id { get; set; }
    public decimal? PriceLimit { get; set; }

    // Neither of these is part of the actual API response -- both are stamped by
    // CreatePublishedNDISSupportItemPriceAsync from the item/category it just created, purely so
    // callers can assert the estimation line snapshot matches (or filter on it).
    public string SupportItemNumber { get; set; } = string.Empty;
    public int SupportCategoryNumber { get; set; }
}

internal sealed class EstimationDto
{
    public Guid Id { get; set; }
    public bool IsFavourite { get; set; }
    public string? AliasName { get; set; }
    public bool IsOwner { get; set; }
    public List<EstimationLineDto> Items { get; set; } = [];
    public List<EstimationSharedConsumerDto> SharedConsumers { get; set; } = [];
}

internal sealed class EstimationSharedConsumerDto
{
    public Guid Id { get; set; }
    public Guid? ConsumerId { get; set; }
    public string ConsumerFullName { get; set; } = string.Empty;
    public string ConsumerEmail { get; set; } = string.Empty;
    public bool IsPending { get; set; }
    public DateTime? InvitedDate { get; set; }
}

internal sealed class EstimationLineDto
{
    public string SupportItemNumber { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal? Subtotal { get; set; }
}

internal sealed class EstimationExportDto
{
    public Guid Id { get; set; }
    public Guid EstimationId { get; set; }
    public string Status { get; set; } = string.Empty;
}
