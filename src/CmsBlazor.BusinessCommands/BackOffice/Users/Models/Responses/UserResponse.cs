using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BusinessCommands.BackOffice.Users.Models.Responses;

public sealed class UserResponse : BaseResponse<UserItemResult, UserResponse>
{
    public override ObjectResult ToActionResult()
    {
        if (Success)
            return new OkObjectResult(this);

        switch (ErrorCode)
        {
            case UserCommandHandlerErrorCodes.ValidationFailed:
                return new BadRequestObjectResult(this);
            case UserCommandHandlerErrorCodes.NotFound:
                return new NotFoundObjectResult(this);
            default:
                return new ObjectResult(this) { StatusCode = 520 };
        }
    }
}
