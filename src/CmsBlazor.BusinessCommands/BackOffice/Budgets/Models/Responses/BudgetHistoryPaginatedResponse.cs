using CmsBlazor.BusinessCommands.BackOffice.Budgets.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Budgets.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BusinessCommands.BackOffice.Budgets.Models.Responses;

public sealed class BudgetHistoryPaginatedResponse : BasePaginatedResponse<BudgetHistoryItemResult, BudgetHistoryPaginatedResponse>
{
    public override ObjectResult ToActionResult()
    {
        if (Success)
        {
            return new OkObjectResult(this);
        }

        return ErrorCode switch
        {
            BudgetQueryHandlerErrorCodes.NotFound => new NotFoundObjectResult(this),
            _ => new ObjectResult(this) { StatusCode = 520 }
        };
    }
}
