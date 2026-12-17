using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses;

public sealed class EstimationResponse : BaseResponse<EstimationItemResult, EstimationResponse>
{
    public override ObjectResult ToActionResult()
    {
        if (Success)
            return new OkObjectResult(this);

        switch (ErrorCode)
        {
            case EstimationCommandHandlerErrorCodes.ValidationFailed:
                return new BadRequestObjectResult(this);
            case EstimationCommandHandlerErrorCodes.NotFound:
            case EstimationQueryHandlerErrorCodes.NotFound:
                return new NotFoundObjectResult(this);
            default:
                return new ObjectResult(this) { StatusCode = 520 };
        }
    }
}
