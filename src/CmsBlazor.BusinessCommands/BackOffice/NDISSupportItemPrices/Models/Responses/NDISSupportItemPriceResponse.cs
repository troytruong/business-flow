using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Responses;

public sealed class NDISSupportItemPriceResponse : BaseResponse<NDISSupportItemPriceItemResult, NDISSupportItemPriceResponse>
{
    public override ObjectResult ToActionResult()
    {
        if (Success)
            return new OkObjectResult(this);

        switch (ErrorCode)
        {
            case NDISSupportItemPriceCommandHandlerErrorCodes.ValidationFailed:
                return new BadRequestObjectResult(this);
            case NDISSupportItemPriceCommandHandlerErrorCodes.NotFound:
                return new NotFoundObjectResult(this);
            default:
                return new ObjectResult(this) { StatusCode = 520 };
        }
    }
}
