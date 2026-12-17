using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using Bunit;
using Bunit.TestDoubles;
using CmsBlazor.BackOffice.WebUI.Components.Pages;
using CmsBlazor.BackOffice.WebUI.Models;
using CmsBlazor.BackOffice.WebUI.Services;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CmsBlazor.BackOffice.WebUI.Tests;

// Drives SupportCatalogue.razor's actual render tree + event handlers directly (no browser, no
// SignalR, no Docker) to isolate whether the search box's C# wiring is broken, independently of
// anything browser/environment-specific a live manual test can't rule out.
public sealed class SupportCatalogueTests : TestContext
{
    private readonly RecordingHandler _handler = new();

    public SupportCatalogueTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;

        var authContext = this.AddTestAuthorization();
        authContext.SetAuthorized("Test Admin");
        authContext.SetClaims(new Claim(AdminClaimTypes.AccessToken, "fake-admin-token"));

        var httpClient = new HttpClient(_handler) { BaseAddress = new Uri("http://backoffice-api.test") };
        Services.AddSingleton(new BackOfficeApiClient(httpClient));
        Services.AddScoped<CurrentAdminAccessor>();
    }

    [Fact]
    public async Task Typing_in_search_box_and_clicking_Search_sends_the_search_term_to_the_API()
    {
        _handler.CategoriesResponse = MakeCategoriesResponse();
        _handler.GroupsResponse = MakeGroupsResponse();
        _handler.ItemsResponse = MakeItemsResponse(includeOnlyCoordination: false);

        var cut = RenderComponent<SupportCatalogue>();

        // Wait for OnInitializedAsync's initial loads (categories/groups/items) to settle.
        cut.WaitForState(() => cut.FindAll("table.data-table tr").Count > 1);
        Assert.Equal(2, cut.FindAll("tbody tr").Count);

        var input = cut.Find("input");
        _handler.ItemsResponse = MakeItemsResponse(includeOnlyCoordination: true);
        await cut.InvokeAsync(() => input.Change("Coordination"));

        var searchButton = cut.FindAll("button").First(b => b.TextContent.Trim() == "Search");
        await cut.InvokeAsync(() => searchButton.Click());

        cut.WaitForState(() => cut.FindAll("tbody tr").Count == 1);

        var lastItemsRequest = _handler.Requests.Last(r => r.RequestUri!.AbsolutePath.Contains("ndissupportitems"));
        var query = lastItemsRequest.RequestUri!.Query;
        Assert.Contains("searchTerm=Coordination", query);
    }

    [Fact]
    public async Task Selecting_a_category_in_the_dropdown_sends_its_id_to_the_API()
    {
        _handler.CategoriesResponse = MakeCategoriesResponse();
        _handler.GroupsResponse = MakeGroupsResponse();
        _handler.ItemsResponse = MakeItemsResponse(includeOnlyCoordination: false);

        var cut = RenderComponent<SupportCatalogue>();
        cut.WaitForState(() => cut.FindAll("table.data-table tr").Count > 1);

        // NDISCategoryDropdown replaces the native <select>/<optgroup> category filter (Chrome/Edge
        // on macOS ignore author CSS on <optgroup>, so it's a custom-rendered popup instead) --
        // drive its actual click interaction rather than a native <select> @bind, to catch a
        // regression in that hand-built open/select wiring specifically.
        await cut.InvokeAsync(() => cut.Find("button.ndis-dropdown__trigger").Click());
        var categoryOption = cut.FindAll("div.ndis-dropdown__option")
            .First(o => o.TextContent.Contains("Assistance with Daily Life"));
        await cut.InvokeAsync(() => categoryOption.Click());

        cut.WaitForAssertion(() =>
        {
            var lastItemsRequest = _handler.Requests.Last(r => IsItemsRequest(r));
            Assert.Contains($"ndisSupportCategoryId={CategoryId}", lastItemsRequest.RequestUri!.Query);
        });
    }

    [Fact]
    public async Task Every_click_of_the_Search_button_sends_a_fresh_request_even_with_unchanged_filters()
    {
        _handler.CategoriesResponse = MakeCategoriesResponse();
        _handler.GroupsResponse = MakeGroupsResponse();
        _handler.ItemsResponse = MakeItemsResponse(includeOnlyCoordination: false);

        var cut = RenderComponent<SupportCatalogue>();
        cut.WaitForState(() => cut.FindAll("table.data-table tr").Count > 1);

        var itemsRequestsBefore = _handler.Requests.Count(r => IsItemsRequest(r));
        var searchButton = cut.FindAll("button").First(b => b.TextContent.Trim() == "Search");

        // Click three times in a row with no change to search term/category/group in between --
        // a legitimate click must always re-query, never get silently skipped because "nothing
        // changed" (no debounce/memoization is wanted here).
        for (var i = 0; i < 3; i++)
        {
            await cut.InvokeAsync(() => searchButton.Click());
        }

        var itemsRequestsAfter = _handler.Requests.Count(r => IsItemsRequest(r));
        Assert.Equal(itemsRequestsBefore + 3, itemsRequestsAfter);
    }

    private static bool IsItemsRequest(HttpRequestMessage request)
    {
        var path = request.RequestUri!.AbsolutePath;
        return path.Contains("ndissupportitems") && !path.Contains("prices");
    }

    private static HttpResponseMessage MakeCategoriesResponse()
    {
        var payload = new PaginatedApiResponse<NDISSupportCategoryDto>
        {
            Success = true,
            Data = new PaginatedData<NDISSupportCategoryDto>
            {
                Items =
                [
                    new NDISSupportCategoryDto { Id = CategoryId, SupportCategoryNumber = 1, SupportCategoryName = "Assistance with Daily Life", SupportCategoryNamePace = "Assistance with Daily Life" }
                ],
                TotalCount = 1,
                TotalFilteredCount = 1
            }
        };
        return JsonResponse(payload);
    }

    private static HttpResponseMessage MakeGroupsResponse()
    {
        var payload = new PaginatedApiResponse<NDISRegistrationGroupDto>
        {
            Success = true,
            Data = new PaginatedData<NDISRegistrationGroupDto>
            {
                Items = [new NDISRegistrationGroupDto { Id = GroupId, RegistrationGroupNumber = "0107", RegistrationGroupName = "Household Tasks" }],
                TotalCount = 1,
                TotalFilteredCount = 1
            }
        };
        return JsonResponse(payload);
    }

    private static readonly Guid CategoryId = Guid.NewGuid();
    private static readonly Guid GroupId = Guid.NewGuid();

    private static HttpResponseMessage MakeItemsResponse(bool includeOnlyCoordination)
    {
        var items = new List<NDISSupportItemDto>
        {
            new()
            {
                Id = Guid.NewGuid(),
                SupportItemNumber = "01_002_0107_1_1",
                SupportItemName = "Support Coordination",
                NDISSupportCategoryId = CategoryId,
                NDISRegistrationGroupId = GroupId,
                Unit = "H",
                Type = "Standard",
                StartDate = DateTime.UtcNow,
                EndDate = DateTime.UtcNow.AddYears(1)
            }
        };

        if (!includeOnlyCoordination)
        {
            items.Add(new NDISSupportItemDto
            {
                Id = Guid.NewGuid(),
                SupportItemNumber = "01_013_0107_1_1",
                SupportItemName = "Assistance with Daily Life",
                NDISSupportCategoryId = CategoryId,
                NDISRegistrationGroupId = GroupId,
                Unit = "H",
                Type = "Standard",
                StartDate = DateTime.UtcNow,
                EndDate = DateTime.UtcNow.AddYears(1)
            });
        }

        var payload = new PaginatedApiResponse<NDISSupportItemDto>
        {
            Success = true,
            Data = new PaginatedData<NDISSupportItemDto> { Items = items, TotalCount = items.Count, TotalFilteredCount = items.Count }
        };
        return JsonResponse(payload);
    }

    private static HttpResponseMessage JsonResponse<T>(T payload)
    {
        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(payload, options: JsonDefaults.Options)
        };
        return response;
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = [];
        public HttpResponseMessage? CategoriesResponse { get; set; }
        public HttpResponseMessage? GroupsResponse { get; set; }
        public HttpResponseMessage? ItemsResponse { get; set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            var path = request.RequestUri!.AbsolutePath;
            HttpResponseMessage response = path switch
            {
                var p when p.Contains("ndissupportcategories") => Clone(CategoriesResponse!),
                var p when p.Contains("ndisregistrationgroups") => Clone(GroupsResponse!),
                var p when p.Contains("ndissupportitems") && !p.Contains("prices") => Clone(ItemsResponse!),
                _ => new HttpResponseMessage(HttpStatusCode.NotFound)
            };
            return Task.FromResult(response);
        }

        // Each GET in this test flow re-reads the same canned response object; HttpResponseMessage
        // can only be consumed once, so hand back a fresh clone of the content each time.
        private static HttpResponseMessage Clone(HttpResponseMessage source)
        {
            var bytes = source.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult();
            var clone = new HttpResponseMessage(source.StatusCode)
            {
                Content = new ByteArrayContent(bytes)
            };
            foreach (var header in source.Content.Headers)
            {
                clone.Content.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }
            return clone;
        }
    }
}
