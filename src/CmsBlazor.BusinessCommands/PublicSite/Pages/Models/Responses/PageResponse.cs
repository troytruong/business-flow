using CmsBlazor.BusinessCommands.PublicSite.Pages.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.Pages.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BusinessCommands.PublicSite.Pages.Models.Responses;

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
            case PageQueryHandlerErrorCodes.NotFound:
                return new NotFoundObjectResult(this);
            default:
                return new ObjectResult(this) { StatusCode = 520 }; // 520: Web Server Returned an Unknown Error
        }
    }
}
    