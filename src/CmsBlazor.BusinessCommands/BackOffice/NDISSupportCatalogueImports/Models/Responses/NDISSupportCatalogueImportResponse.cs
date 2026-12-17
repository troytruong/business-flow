using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.Models.Responses;

public sealed class NDISSupportCatalogueImportResponse : BaseResponse<NDISSupportCatalogueImportItemResult, NDISSupportCatalogueImportResponse>
{
    public override ObjectResult ToActionResult()
    {
        if (Success)
            return new OkObjectResult(this);

        switch (ErrorCode)
        {
            case NDISSupportCatalogueImportCommandHandlerErrorCodes.ValidationFailed:
                return new BadRequestObjectResult(this);
            case NDISSupportCatalogueImportCommandHandlerErrorCodes.NotFound:
                return new NotFoundObjectResult(this);
            default:
                return new ObjectResult(this) { StatusCode = 520 };
        }
    }
}
