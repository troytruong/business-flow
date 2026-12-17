using CmsBlazor.Core.Filters;
using Microsoft.Extensions.DependencyInjection;

namespace CmsBlazor.Core.Extensions;

public static class MvcBuilderExtensions
{
    // Every error answers as a standard ValidationProblemDetails ({type, title, status, errors,
    // traceId}): [ApiController] already answers an annotation failure that way (keyed by field);
    // ValidationProblemResultFilter shapes every other error result the same (keyed by error code).
    public static IMvcBuilder AddValidationProblemErrors(this IMvcBuilder mvc)
        => mvc.AddMvcOptions(options => options.Filters.Add(new ValidationProblemResultFilter()));
}
