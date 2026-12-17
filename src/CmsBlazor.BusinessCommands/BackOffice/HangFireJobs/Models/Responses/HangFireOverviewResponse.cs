using CmsBlazor.Core.Abstracts;
using CmsBlazor.Integration.HangFireProvider.Models;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BusinessCommands.BackOffice.HangFireJobs.Models.Responses;

// Doesn't derive from BaseResponse<TItemResult,TResponse> — that base constrains TItemResult to
// BaseItemResult<T> (a Guid Id plus CreatedDate/ModifiedDate), which doesn't fit Hangfire's own
// DTOs (string job ids, state-specific timestamps, no audit trail). Built directly on
// BaseApiResponse<TSelf> instead, keeping the same Success/Message/ErrorCode/Ok/Fail/ToActionResult envelope.
public sealed class HangFireOverviewResponse : BaseApiResponse<HangFireOverviewResponse>
{
    public HangFireOverviewResult Data { get; set; }

    public override ObjectResult ToActionResult()
    {
        if (Success)
        {
            return new OkObjectResult(this);
        }

        return new ObjectResult(this) { StatusCode = 520 };
    }
}
