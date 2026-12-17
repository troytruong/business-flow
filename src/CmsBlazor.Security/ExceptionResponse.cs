using CmsBlazor.Core.Abstracts;
using CmsBlazor.Security.Enums;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.Security;
public sealed class ExceptionResponse: BaseApiResponse<ExceptionResponse>, IExceptionResponse
{
    public Exception Exception { get; set; }

    public override ObjectResult ToActionResult()
    {
        switch (ErrorCode)
        {
            case CmsExceptionCodes.InternalError:
                return new ObjectResult(this) { StatusCode = 520 }; // 520: Web Server Returned an Unknown Error
            default:
                return new ObjectResult(this) { StatusCode = 520 }; // 520: Web Server Returned an Unknown Error
        }
    }
}