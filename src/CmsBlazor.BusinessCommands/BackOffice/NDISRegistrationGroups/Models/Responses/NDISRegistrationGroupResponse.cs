using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Responses;

public sealed class NDISRegistrationGroupResponse : BaseResponse<NDISRegistrationGroupItemResult, NDISRegistrationGroupResponse>
{
    public override ObjectResult ToActionResult()
    {
        if (Success)
            return new OkObjectResult(this);

        switch (ErrorCode)
        {
            case NDISRegistrationGroupCommandHandlerErrorCodes.ValidationFailed:
                return new BadRequestObjectResult(this);
            case NDISRegistrationGroupCommandHandlerErrorCodes.NotFound:
                return new NotFoundObjectResult(this);
            default:
                return new ObjectResult(this) { StatusCode = 520 };
        }
    }
}
