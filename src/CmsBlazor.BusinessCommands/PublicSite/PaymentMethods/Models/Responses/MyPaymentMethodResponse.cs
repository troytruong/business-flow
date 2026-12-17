using CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.Models.Responses;

public sealed class MyPaymentMethodResponse : BaseApiResponse<MyPaymentMethodResponse>
{
    public MyPaymentMethodItemResult Data { get; set; }

    public override ObjectResult ToActionResult()
    {
        if (Success)
        {
            return new OkObjectResult(this);
        }

        return ErrorCode switch
        {
            PaymentMethodCommandHandlerErrorCodes.ValidationFailed => new BadRequestObjectResult(this),
            PaymentMethodCommandHandlerErrorCodes.NotFound => new NotFoundObjectResult(this),
            _ => new ObjectResult(this) { StatusCode = 520 }
        };
    }
}
