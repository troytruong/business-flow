using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Responses;

public sealed class NDISRegistrationGroupPaginatedResponse : BasePaginatedResponse<NDISRegistrationGroupItemResult, NDISRegistrationGroupPaginatedResponse>
{
    public override ObjectResult ToActionResult()
    {
        if (Success)
            return new OkObjectResult(this);

        switch (ErrorCode)
        {
            case NDISRegistrationGroupQueryHandlerErrorCodes.InvalidSearchCriteria:
                return new BadRequestObjectResult(this);
            case NDISRegistrationGroupQueryHandlerErrorCodes.NotFound:
                return new NotFoundObjectResult(this);
            default:
                return new ObjectResult(this) { StatusCode = 520 };
        }
    }
}
