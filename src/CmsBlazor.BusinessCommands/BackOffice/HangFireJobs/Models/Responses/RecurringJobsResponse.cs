using CmsBlazor.Core.Abstracts;
using CmsBlazor.Integration.HangFireProvider.Models;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BusinessCommands.BackOffice.HangFireJobs.Models.Responses;

// See HangFireOverviewResponse for why this doesn't derive from BaseResponse<TItemResult,TResponse>.
public sealed class RecurringJobsResponse : BaseApiResponse<RecurringJobsResponse>
{
    public IReadOnlyList<RecurringJobResult> Data { get; set; }

    public override ObjectResult ToActionResult()
    {
        if (Success)
        {
            return new OkObjectResult(this);
        }

        return new ObjectResult(this) { StatusCode = 520 };
    }
}
