namespace CmsBlazor.Core.Interfaces;

// What every API response says about itself, whatever data it carries.
public interface IApiResponse
{
    bool Success { get; }
    string Message { get; }

    // The feature's own error code when it failed (ValidationFailed, NotFound...) -- the key its
    // message goes under in the ValidationProblemDetails the API answers with.
    Enum ErrorCode { get; }
}
