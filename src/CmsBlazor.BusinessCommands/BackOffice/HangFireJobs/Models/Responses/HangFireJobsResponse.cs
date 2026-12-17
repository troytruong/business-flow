using CmsBlazor.BusinessCommands.BackOffice.HangFireJobs.Models.Enums;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Integration.HangFireProvider.Models;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BusinessCommands.BackOffice.HangFireJobs.Models.Responses;

// See HangFireOverviewResponse for why this doesn't derive from BaseResponse<TItemResult,TResponse>.
public sealed class HangFireJobsResponse : BaseApiResponse<HangFireJobsResponse>
{
    public IReadOnlyList<HangFireJobResult> Data { get; set; }

    public override ObjectResult ToActionResult()
    {
        if (Success)
        {
            return new OkObjectResult(this);
        }

        switch (ErrorCode)
        {
            case HangFireQueryHandlerErrorCodes.ValidationFailed:
                return new BadRequestObjectResult(this);
            default:
                return new ObjectResult(this) { StatusCode = 520 };
        }
    }
}
