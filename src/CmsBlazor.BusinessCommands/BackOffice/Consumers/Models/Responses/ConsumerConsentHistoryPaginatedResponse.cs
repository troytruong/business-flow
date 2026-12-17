using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses;

// A plain list, not BaseResponse<TItemResult,TResponse> -- history rows have no natural single-item
// "the" result the way a create/update command does, and BasePaginatedResponse would be overkill
// for what's at most a handful of rows per consumer (one per consent type per status change). Same
// shape as HangFireJobs' RecurringJobsResponse for the same reason.
public sealed class ConsumerConsentHistoryPaginatedResponse : BasePaginatedResponse<ConsumerConsentHistoryItemResult, ConsumerConsentHistoryPaginatedResponse>
{
    public override ObjectResult ToActionResult()
    {
        if (Success)
        {
            return new OkObjectResult(this);
        }

        return ErrorCode switch
        {
            ConsumerQueryHandlerErrorCodes.NotFound => new NotFoundObjectResult(this),
            _ => new ObjectResult(this) { StatusCode = 520 }
        };
    }
}
