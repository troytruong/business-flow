using CmsBlazor.BusinessCommands.PublicSite.NDISSupportCategories.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.NDISSupportCategories.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BusinessCommands.PublicSite.NDISSupportCategories.Models.Responses;

public sealed class NDISSupportCategoryPaginatedResponse : BasePaginatedResponse<NDISSupportCategoryItemResult, NDISSupportCategoryPaginatedResponse>
{
    public override ObjectResult ToActionResult()
    {
        if (Success)
            return new OkObjectResult(this);

        switch (ErrorCode)
        {
            case NDISSupportCategoryQueryHandlerErrorCodes.InvalidSearchCriteria:
                return new BadRequestObjectResult(this);
            default:
                return new ObjectResult(this) { StatusCode = 520 };
        }
    }
}
