using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.Models.Responses;

public sealed class ProductTypeResponse : BaseResponse<ProductTypeItemResult, ProductTypeResponse>
{
    public override ObjectResult ToActionResult()
    {
        if (Success)
            return new OkObjectResult(this);

        return ErrorCode switch
        {
            ProductCommandHandlerErrorCodes.ValidationFailed => new BadRequestObjectResult(this),
            ProductCommandHandlerErrorCodes.NotFound => new NotFoundObjectResult(this),
            ProductQueryHandlerErrorCodes.NotFound => new NotFoundObjectResult(this),
            _ => new ObjectResult(this) { StatusCode = 520 }
        };
    }
}
