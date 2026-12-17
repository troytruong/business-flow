using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Responses;

public sealed class NDISSupportItemPricePaginatedResponse : BasePaginatedResponse<NDISSupportItemPriceItemResult, NDISSupportItemPricePaginatedResponse>
{
    public override ObjectResult ToActionResult()
    {
        if (Success)
            return new OkObjectResult(this);

        switch (ErrorCode)
        {
            case NDISSupportItemPriceQueryHandlerErrorCodes.InvalidSearchCriteria:
                return new BadRequestObjectResult(this);
            case NDISSupportItemPriceQueryHandlerErrorCodes.NotFound:
                return new NotFoundObjectResult(this);
            default:
                return new ObjectResult(this) { StatusCode = 520 };
        }
    }
}
