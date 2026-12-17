using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses;

public sealed class ConsumerCreditResponse : BaseResponse<ConsumerCreditItemResult, ConsumerCreditResponse>
{
    public override ObjectResult ToActionResult()
    {
        if (Success)
            return new OkObjectResult(this);

        return ErrorCode switch
        {
            ConsumerCommandHandlerErrorCodes.ValidationFailed => new BadRequestObjectResult(this),
            ConsumerCommandHandlerErrorCodes.NotFound => new NotFoundObjectResult(this),
            _ => new ObjectResult(this) { StatusCode = 520 }
        };
    }
}
