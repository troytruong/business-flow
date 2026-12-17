using CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Responses;

public sealed class EstimationPriceResponse : BaseApiResponse<EstimationPriceResponse>
{
    public EstimationPriceItemResult Data { get; set; }

    public override ObjectResult ToActionResult()
    {
        if (Success)
        {
            return new OkObjectResult(this);
        }

        return ErrorCode switch
        {
            CreditQueryHandlerErrorCodes.NotFound => new NotFoundObjectResult(this),
            _ => new ObjectResult(this) { StatusCode = 520 }
        };
    }
}
