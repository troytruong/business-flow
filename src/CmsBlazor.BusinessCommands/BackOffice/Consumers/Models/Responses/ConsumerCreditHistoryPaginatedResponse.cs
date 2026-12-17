using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses;

// A plain list, not BaseResponse<TItemResult,TResponse> -- same reasoning as
// ConsumerConsentHistoryPaginatedResponse: history rows have no natural single-item "the" result, and this
// is at most a handful of rows per consumer.
public sealed class ConsumerCreditHistoryPaginatedResponse : BasePaginatedResponse<ConsumerCreditHistoryItemResult, ConsumerCreditHistoryPaginatedResponse>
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
