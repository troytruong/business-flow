using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses;

// Only DeclineEstimationSharingCommandHandler uses this -- every other assigned-consumer action
// (Assign/Remove/Invite) returns the whole owning EstimationResponse instead, since the caller
// there is the owner viewing their estimation. Decline has no such caller (anonymous, keyed by
// token, no estimation-level view to return), so its response is just the one row that got removed.
public sealed class EstimationSharedConsumerResponse : BaseResponse<EstimationSharedConsumerItemResult, EstimationSharedConsumerResponse>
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
                return new NotFoundObjectResult(this);
            default:
                return new ObjectResult(this) { StatusCode = 520 };
        }
    }
}
