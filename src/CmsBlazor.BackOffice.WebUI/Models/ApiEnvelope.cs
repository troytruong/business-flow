namespace CmsBlazor.BackOffice.WebUI.Models;

// Mirrors CmsBlazor.Core.Abstracts.BaseApiResponse<T> / BaseResponse<T>'s JSON shape on success; an
// error is an ApiProblem (below).
public sealed class ApiResponse<T>
{
    public T? Data { get; set; }
    public string? ErrorCode { get; set; }
    public bool Success { get; set; }
    public string? Message { get; set; }
}

// Mirrors BasePaginatedResponse<T,T> -- Data is a PaginatedResult<T>, not T directly.
public sealed class PaginatedApiResponse<T>
{
    public PaginatedData<T>? Data { get; set; }
    public string? ErrorCode { get; set; }
    public bool Success { get; set; }
    public string? Message { get; set; }
}

public sealed class PaginatedData<T>
{
    public List<T> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int TotalFilteredCount { get; set; }
}

// Every error the APIs answer: a standard ValidationProblemDetails. Errors is keyed by request field
// when the request itself was rejected, otherwise by the error code ("NotFound", "ValidationFailed",
// "Unauthorized"...) -- each key with its messages.
public sealed class ApiProblem
{
    public string? Title { get; set; }
    public int? Status { get; set; }
    public Dictionary<string, string[]>? Errors { get; set; }

    // What to show a person: every message, once each -- the title when there are none.
    public string? ToMessage() => Errors is { Count: > 0 }
        ? string.Join(" ", Errors.Values.SelectMany(messages => messages).Distinct())
        : Title;

    // The problem in an error response's body, or null when the body isn't one (empty, HTML...).
    public static ApiProblem? Parse(string? body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return null;
        }

        try
        {
            return System.Text.Json.JsonSerializer.Deserialize<ApiProblem>(body, JsonDefaults.Options);
        }
        catch (System.Text.Json.JsonException)
        {
            return null;
        }
    }
}
