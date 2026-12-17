using System.Net;
using CmsBlazor.Core.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;

namespace CmsBlazor.Core.Filters;

// Every error an API answers is a standard ValidationProblemDetails -- {type, title, status, errors,
// traceId}. A request its annotations reject already is one: ASP.NET's own, keyed by field. Every
// other error result is turned into one here, keyed by what went wrong:
// - a failed response (a handler's or a validation handler's) -> its error code, with its message as
//   the title, at the status its ToActionResult chose;
// - the exception filter's 500 the same way (its code is InternalError);
// - a bare status -- Cms*Authorize's 401/403, a NotFound() -- -> the status's name ("Unauthorized").
// Always-run, so it also sees results that short-circuit the pipeline (authorization, exceptions);
// ordered before ASP.NET's ClientErrorResultFilter (-2000), so bare statuses get this shape too.
public sealed class ValidationProblemResultFilter : IAlwaysRunResultFilter, IOrderedFilter
{
    public int Order => -3000;

    public void OnResultExecuting(ResultExecutingContext context)
    {
        var http = context.HttpContext;
        var problem = context.Result switch
        {
            ObjectResult { Value: ValidationProblemDetails } => null,
            ObjectResult { Value: IExceptionResponse { Success: false } response } result
                => Problem(http, result.StatusCode ?? StatusCodes.Status500InternalServerError, response.ErrorCode?.ToString(), response.Message, response.Exception),
            ObjectResult { Value: IApiResponse { Success: false } response } result
                => Problem(http, result.StatusCode ?? StatusCodes.Status500InternalServerError, response.ErrorCode?.ToString(), response.Message),
            ObjectResult { Value: ProblemDetails details } result
                => Problem(http, result.StatusCode ?? details.Status ?? StatusCodes.Status500InternalServerError, null, details.Detail ?? details.Title),
            ObjectResult { StatusCode: >= 400 } result => Problem(http, result.StatusCode.Value, null, result.Value as string),
            IStatusCodeActionResult { StatusCode: >= 400 } result => Problem(http, result.StatusCode.Value, null, null),
            ForbidResult => Problem(http, StatusCodes.Status403Forbidden, null, null),
            ChallengeResult => Problem(http, StatusCodes.Status401Unauthorized, null, null),
            _ => null
        };

        if (problem != null)
        {
            context.Result = problem;
        }
    }

    public void OnResultExecuted(ResultExecutedContext context)
    {
    }

    private static ObjectResult Problem(HttpContext http, int status, string key, string message, Exception? exception = null)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            message = status switch
            {
                StatusCodes.Status401Unauthorized => "A valid access token is required.",
                StatusCodes.Status403Forbidden => "You don't have permission to do this.",
                _ => ReasonPhrases.GetReasonPhrase(status) is { Length: > 0 } reason ? $"{reason}." : "The request failed."
            };
        }

        var errors = new ModelStateDictionary();
        if (exception is not null)
        {
            errors.AddModelError(exception.GetType().Name, exception.Message);
            while (exception.InnerException != null)
            {
                errors.AddModelError(exception.InnerException.GetType().Name, exception.InnerException.Message);
                exception = exception.InnerException;
            }
        }
        else
        {
            errors.AddModelError(key ?? (Enum.IsDefined(typeof(HttpStatusCode), status) ? ((HttpStatusCode)status).ToString() : "Error"), message);
        }    

        // ASP.NET's own factory, as for an annotation failure: the status's type link and the traceId.
        var details = http.RequestServices.GetRequiredService<ProblemDetailsFactory>()
            .CreateValidationProblemDetails(http, errors, status, message,
            detail: exception?.StackTrace);
        return new ObjectResult(details)
        {
            StatusCode = status,
            ContentTypes = { "application/problem+json" }
        };
    }
}
