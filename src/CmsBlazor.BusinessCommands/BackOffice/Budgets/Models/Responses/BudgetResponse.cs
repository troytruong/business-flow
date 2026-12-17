using CmsBlazor.BusinessCommands.BackOffice.Budgets.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Budgets.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BusinessCommands.BackOffice.Budgets.Models.Responses;

public sealed class BudgetResponse : BaseApiResponse<BudgetResponse>
{
    public BudgetItemResult Data { get; set; }

    public override ObjectResult ToActionResult()
    {
        if (Success)
        {
            return new OkObjectResult(this);
        }

        return ErrorCode switch
        {
            BudgetCommandHandlerErrorCodes.ValidationFailed => new BadRequestObjectResult(this),
            BudgetCommandHandlerErrorCodes.NotFound => new NotFoundObjectResult(this),
            BudgetQueryHandlerErrorCodes.NotFound => new NotFoundObjectResult(this),
            _ => new ObjectResult(this) { StatusCode = 520 }
        };
    }
}
