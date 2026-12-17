using CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Responses;

/// <summary>
/// Response model for HTTTP status code messages and data for page-related operations.
/// </summary>
public sealed class PageResponse : BaseResponse<PageItemResult, PageResponse>
{
    /// <summary>
    /// Converts the response to an appropriate IActionResult based on the success status and error code.
    /// </summary>
    /// <returns> An IActionResult representing the HTTP response. </returns>
    public override ObjectResult ToActionResult()
    {
        if (Success)
            return new OkObjectResult(this);

        switch (ErrorCode)
        {
            case PageCommandHandlerErrorCodes.ValidationFailed:
                return new BadRequestObjectResult(this);
            // PageQueryHandlerErrorCodes is a distinct enum type from PageCommandHandlerErrorCodes
            // (both declared in this namespace) -- GetPageByIdQueryHandler's validator fails with
            // this NotFound value, not the command one, so it needs its own case or it silently
            // falls through to the 520 default below.
            case PageQueryHandlerErrorCodes.NotFound:
            case PageCommandHandlerErrorCodes.NotFound:
                return new NotFoundObjectResult(this);
            case PageCommandHandlerErrorCodes.CreationFailed:
                return new ObjectResult(this) { StatusCode = 520 }; // 520: Web Server Returned an Unknown Error
            default:
                return new ObjectResult(this) { StatusCode = 520 }; // 520: Web Server Returned an Unknown Error
        }
    }
}
    