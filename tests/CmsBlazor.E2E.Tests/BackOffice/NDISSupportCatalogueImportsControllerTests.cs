using System.Net;
using System.Net.Http.Json;
using System.Text;
using CmsBlazor.E2E.Tests.Infrastructure;
using Xunit;
using static CmsBlazor.E2E.Tests.Infrastructure.HttpRequestExtensions;

namespace CmsBlazor.E2E.Tests.BackOffice;

[Collection("E2E")]
public sealed class NDISSupportCatalogueImportsControllerTests
{
    private readonly E2EFixture _fx;

    public NDISSupportCatalogueImportsControllerTests(E2EFixture fixture)
    {
        _fx = fixture;
    }

    [Fact]
    public async Task Uploading_a_valid_catalogue_csv_completes_and_upserts_the_expected_rows()
    {
        var suffix = Random.Shared.Next(100_000, 999_999);
        var itemNumber = $"E2E_UP_{suffix}";
        var categoryNumber = 90_000_000 + suffix;
        var groupNumber = $"EU{suffix}";
        var csv = BuildCatalogueCsv(itemNumber, categoryNumber, groupNumber);

        using var content = new MultipartFormDataContent();
        using var fileContent = new ByteArrayContent(Encoding.UTF8.GetBytes(csv));
        fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("text/csv");
        content.Add(fileContent, "file", "e2e-catalogue.csv");

        using var uploadRequest = NewAuthorizedRequest(HttpMethod.Post, "/api/ndissupportcatalogueimports/v1", _fx.AdminAccessToken);
        uploadRequest.Content = content;
        using var uploadResponse = await _fx.BackOfficeApi.SendAsync(uploadRequest);
        Assert.Equal(HttpStatusCode.OK, uploadResponse.StatusCode);
        var import = await ReadDataAsync<NDISSupportCatalogueImportDto>(uploadResponse);
        Assert.Equal("Pending", import.Status);

        NDISSupportCatalogueImportDto? finalState = null;
        for (var attempt = 0; attempt < 10; attempt++)
        {
            await Task.Delay(TimeSpan.FromSeconds(1));
            using var statusResponse = await SendAsync(HttpMethod.Get, $"/api/ndissupportcatalogueimports/v1/{import.Id}");
            finalState = await ReadDataAsync<NDISSupportCatalogueImportDto>(statusResponse);
            if (finalState.Status is "Completed" or "Failed")
            {
                break;
            }
        }

        Assert.NotNull(finalState);
        Assert.Equal("Completed", finalState!.Status);
        Assert.Equal(1, finalState.TotalRowCount);
        Assert.Equal(1, finalState.SucceededRowCount);
        Assert.Equal(0, finalState.FailedRowCount);

        using var listResponse = await SendAsync(HttpMethod.Get, "/api/ndissupportcatalogueimports/v1?pageSize=100");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var list = await ReadPaginatedDataAsync<NDISSupportCatalogueImportDto>(listResponse);
        Assert.Contains(list.Items, i => i.Id == import.Id);

        // Verify + clean up the upserted rows by natural key (import DTOs don't carry the created
        // Ids directly, so look them up the same way an operator browsing the catalogue would).
        using var itemsResponse = await SendAsync(HttpMethod.Get, $"/api/ndissupportitems/v1?searchTerm={Uri.EscapeDataString("E2E Import Verification Item")}");
        var items = await ReadPaginatedDataAsync<ImportedNDISSupportItemDto>(itemsResponse);
        var upserted = Assert.Single(items.Items, i => i.SupportItemNumber == itemNumber);

        Assert.True((await SendAsync(HttpMethod.Delete, $"/api/ndissupportitems/v1/{upserted.Id}")).IsSuccessStatusCode);
        Assert.True((await SendAsync(HttpMethod.Delete, $"/api/ndisregistrationgroups/v1/{upserted.NDISRegistrationGroupId}")).IsSuccessStatusCode);
        Assert.True((await SendAsync(HttpMethod.Delete, $"/api/ndissupportcategories/v1/{upserted.NDISSupportCategoryId}")).IsSuccessStatusCode);
    }

    private static string BuildCatalogueCsv(string itemNumber, int categoryNumber, string groupNumber)
    {
        const string header = "Support Item Number,Support Item Name,Registration Group Number,Registration Group Name,Support Category Number,Support Category Name,Support Category Name (PACE),Unit,Quote,Start date,End Date,Type,ACT,NSW,NT,QLD,SA,TAS,VIC,WA,Remote,Very Remote";
        var row = $"{itemNumber},E2E Import Verification Item,{groupNumber},E2E Import Group,{categoryNumber},E2E Import Category,E2E Import Category,H,No,20240701,20250630,Standard,50.00,55.00,,,,,,,,,";
        return header + "\n" + row + "\n";
    }

    // ── Shared plumbing ────────────────────────────────────────────────────

    private Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, object? body = null)
    {
        var request = NewAuthorizedRequest(method, path, _fx.AdminAccessToken);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, options: JsonDefaults.Options);
        }
        return _fx.BackOfficeApi.SendAsync(request);
    }

    private static async Task<T> ReadDataAsync<T>(HttpResponseMessage response)
    {
        var raw = await response.Content.ReadAsStringAsync();
        var body = System.Text.Json.JsonSerializer.Deserialize<ApiResponse<T>>(raw, JsonDefaults.Options);
        if (body is null || body.Data is null)
        {
            throw new InvalidOperationException($"Response had no data. Status={response.StatusCode}. Raw body: {raw}");
        }
        return body.Data;
    }

    private static async Task<PaginatedData<T>> ReadPaginatedDataAsync<T>(HttpResponseMessage response)
    {
        var body = await response.Content.ReadFromJsonAsync<PaginatedApiResponse<T>>(JsonDefaults.Options);
        if (body is null || body.Data is null)
        {
            throw new InvalidOperationException($"Response had no data. Status={response.StatusCode}");
        }
        return body.Data;
    }
}

internal sealed class NDISSupportCatalogueImportDto
{
    public Guid Id { get; set; }
    public string Status { get; set; } = string.Empty;
    public int TotalRowCount { get; set; }
    public int SucceededRowCount { get; set; }
    public int FailedRowCount { get; set; }
}

internal sealed class ImportedNDISSupportItemDto
{
    public Guid Id { get; set; }
    public string SupportItemNumber { get; set; } = string.Empty;
    public Guid NDISRegistrationGroupId { get; set; }
    public Guid NDISSupportCategoryId { get; set; }
}
