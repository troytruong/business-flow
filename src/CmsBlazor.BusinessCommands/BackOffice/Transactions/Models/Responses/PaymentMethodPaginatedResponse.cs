using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses;

public sealed class PaymentMethodPaginatedResponse : BasePaginatedResponse<PaymentMethodItemResult, PaymentMethodPaginatedResponse>
{
    public override ObjectResult ToActionResult()
    {
        if (Success)
        {
            return new OkObjectResult(this);
        }

        return ErrorCode switch
        {
            TransactionQueryHandlerErrorCodes.NotFound => new NotFoundObjectResult(this),
            _ => new ObjectResult(this) { StatusCode = 520 }
        };
    }
}
