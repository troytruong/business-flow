using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using CmsBlazor.E2E.Tests.Infrastructure;
using Xunit;
using static CmsBlazor.E2E.Tests.Infrastructure.HttpRequestExtensions;

namespace CmsBlazor.E2E.Tests.BackOffice;

[Collection("E2E")]
public sealed class FilesControllerTests
{
    private readonly E2EFixture _fx;

    public FilesControllerTests(E2EFixture fixture)
    {
        _fx = fixture;
    }

    [Fact]
    public async Task Uploaded_file_appears_in_get_and_list_can_be_downloaded_and_then_deleted()
    {
        var fileName = $"e2e-{Guid.NewGuid():N}.txt";
        const string fileText = "E2E file upload verification content.";

        using var content = new MultipartFormDataContent();
        using var fileContent = new ByteArrayContent(Encoding.UTF8.GetBytes(fileText));
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("text/plain");
        content.Add(fileContent, "file", fileName);

        using var uploadRequest = NewAuthorizedRequest(HttpMethod.Post, "/api/files/v1", _fx.AdminAccessToken);
        uploadRequest.Content = content;
        using var uploadResponse = await _fx.BackOfficeApi.SendAsync(uploadRequest);
        Assert.Equal(HttpStatusCode.OK, uploadResponse.StatusCode);
        var uploaded = await ReadDataAsync<FileDto>(uploadResponse);
        Assert.Equal(fileName, uploaded.FileName);
        Assert.Equal(fileText.Length, uploaded.SizeInBytes);

        try
        {
            using var getResponse = await SendAsync(HttpMethod.Get, $"/api/files/v1/{uploaded.Id}");
            Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

            using var listResponse = await SendAsync(HttpMethod.Get, "/api/files/v1?pageSize=100");
            Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
            var list = await ReadPaginatedDataAsync<FileDto>(listResponse);
            Assert.Contains(list.Items, f => f.Id == uploaded.Id);

            using var downloadResponse = await SendAsync(HttpMethod.Get, $"/api/files/v1/{uploaded.Id}/download");
            Assert.Equal(HttpStatusCode.OK, downloadResponse.StatusCode);
            var downloadedText = await downloadResponse.Content.ReadAsStringAsync();
            Assert.Equal(fileText, downloadedText);
        }
        finally
        {
            using var deleteResponse = await SendAsync(HttpMethod.Delete, $"/api/files/v1/{uploaded.Id}");
            Assert.True(deleteResponse.IsSuccessStatusCode);
        }

        using var getAfterDeleteResponse = await SendAsync(HttpMethod.Get, $"/api/files/v1/{uploaded.Id}/download");
        Assert.Equal(HttpStatusCode.NotFound, getAfterDeleteResponse.StatusCode);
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
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<T>>(JsonDefaults.Options);
        if (body is null || body.Data is null)
        {
            throw new InvalidOperationException($"Response had no data. Status={response.StatusCode}");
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

internal sealed class FileDto
{
    public Guid Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeInBytes { get; set; }
}
