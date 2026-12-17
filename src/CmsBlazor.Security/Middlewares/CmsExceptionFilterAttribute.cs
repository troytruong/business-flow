using CmsBlazor.Security.Enums;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.Security.Middlewares;
public class CmsExceptionFilterAttribute : ExceptionFilterAttribute
{
    private readonly ILogger<CmsExceptionFilterAttribute> _logger;

    public CmsExceptionFilterAttribute(ILogger<CmsExceptionFilterAttribute> logger)
    {
        _logger = logger;
    }

    public override void OnException(ExceptionContext context)
    {
        _logger.LogError(context.Exception, context.Exception.Message);
        ToErrorResponse(context, context.Exception.Message);
        base.OnException(context);
    }

    public override async Task OnExceptionAsync(ExceptionContext context)
    {
        _logger.LogError(context.Exception, context.Exception.Message);
        ToErrorResponse(context, context.Exception.Message);
        await base.OnExceptionAsync(context);
    }

    private void ToErrorResponse(ExceptionContext context, string message)
    {
        var response = new ExceptionResponse
        {
            Exception = context.Exception
        }.Fail(message, CmsExceptionCodes.InternalError);
        context.Result = response.ToActionResult();
        context.ExceptionHandled = true;
    }
}