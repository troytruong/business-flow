using CmsBlazor.BusinessCommands.BackOffice.HangFireJobs.Models.Enums;
using CmsBlazor.Core.Abstracts;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BusinessCommands.BackOffice.HangFireJobs.Models.Responses;

// Trigger/remove/requeue/delete are pure actions — Success/Message already say what happened,
// so there's no Data payload to carry.
public sealed class HangFireActionResponse : BaseApiResponse<HangFireActionResponse>
{
    public override ObjectResult ToActionResult()
    {
        if (Success)
        {
            return new OkObjectResult(this);
        }

        switch (ErrorCode)
        {
            case HangFireCommandHandlerErrorCodes.ValidationFailed:
                return new BadRequestObjectResult(this);
            case HangFireCommandHandlerErrorCodes.NotFound:
                return new NotFoundObjectResult(this);
            default:
                return new ObjectResult(this) { StatusCode = 520 };
        }
    }
}
