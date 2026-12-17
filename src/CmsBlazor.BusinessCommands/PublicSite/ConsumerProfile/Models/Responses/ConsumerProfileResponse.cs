using CmsBlazor.BusinessCommands.PublicSite.ConsumerProfile.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.ConsumerProfile.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BusinessCommands.PublicSite.ConsumerProfile.Models.Responses;

public sealed class ConsumerProfileResponse : BaseResponse<ConsumerProfileItemResult, ConsumerProfileResponse>
{
    public override ObjectResult ToActionResult()
    {
        if (Success)
            return new OkObjectResult(this);

        return ErrorCode switch
        {
            ConsumerProfileCommandHandlerErrorCodes.ValidationFailed => new BadRequestObjectResult(this),
            ConsumerProfileCommandHandlerErrorCodes.NotFound => new NotFoundObjectResult(this),
            _ => new ObjectResult(this) { StatusCode = 520 }
        };
    }
}
