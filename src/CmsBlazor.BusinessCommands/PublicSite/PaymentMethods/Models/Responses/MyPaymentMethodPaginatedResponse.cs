using CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.Models.Responses;

public sealed class MyPaymentMethodPaginatedResponse : BasePaginatedResponse<MyPaymentMethodItemResult, MyPaymentMethodPaginatedResponse>
{
    public override ObjectResult ToActionResult()
        => Success ? new OkObjectResult(this) : new ObjectResult(this) { StatusCode = 520 };
}
