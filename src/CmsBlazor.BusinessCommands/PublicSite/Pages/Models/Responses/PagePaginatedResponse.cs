using CmsBlazor.BusinessCommands.PublicSite.Pages.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.Pages.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BusinessCommands.PublicSite.Pages.Models.Responses;

/// <summary>
/// Response model for HTTTP status code messages and data for page-related operations.
/// </summary>
public sealed class PagePaginatedResponse : BasePaginatedResponse<PageItemResult, PagePaginatedResponse>
{
    public override ObjectResult ToActionResult()
    {
        if (Success)
            return new OkObjectResult(this);

        switch (ErrorCode)
        {
            case PageQueryHandlerErrorCodes.InvalidSearchCriteria:
                return new BadRequestObjectResult(this);
            case PageQueryHandlerErrorCodes.QueryExecutionFailed:
                return new ObjectResult(this) { StatusCode = 520 }; // 520: Web Server Returned an Unknown Error
            case PageQueryHandlerErrorCodes.NotFound:
                return new NotFoundObjectResult(this);
            default:
                return new ObjectResult(this) { StatusCode = 520 }; // 520: Web Server Returned an Unknown Error
        }
    }
}
    