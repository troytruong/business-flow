using CmsBlazor.BusinessCommands.PublicSite.NDISSupportItems.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.NDISSupportItems.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BusinessCommands.PublicSite.NDISSupportItems.Models.Responses;

public sealed class NDISSupportItemPaginatedResponse : BasePaginatedResponse<NDISSupportItemItemResult, NDISSupportItemPaginatedResponse>
{
    public override ObjectResult ToActionResult()
    {
        if (Success)
            return new OkObjectResult(this);

        switch (ErrorCode)
        {
            case NDISSupportItemQueryHandlerErrorCodes.InvalidSearchCriteria:
                return new BadRequestObjectResult(this);
            default:
                return new ObjectResult(this) { StatusCode = 520 };
        }
    }
}
