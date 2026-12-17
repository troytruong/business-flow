using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Engine;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Responses;

internal static class CampaignResults
{
    public static ObjectResult Map<TResponse>(TResponse response, Enum errorCode)
        where TResponse : class
        => errorCode switch
        {
            CampaignCommandHandlerErrorCodes.ValidationFailed => new BadRequestObjectResult(response),
            CampaignCommandHandlerErrorCodes.NotFound => new NotFoundObjectResult(response),
            CampaignCommandHandlerErrorCodes.Forbidden => new ObjectResult(response) { StatusCode = 403 },
            CampaignQueryHandlerErrorCodes.NotFound => new NotFoundObjectResult(response),
            _ => new ObjectResult(response) { StatusCode = 520 }
        };
}

public sealed class CampaignResponse : BaseResponse<CampaignItemResult, CampaignResponse>
{
    public override ObjectResult ToActionResult()
        => Success ? new OkObjectResult(this) : CampaignResults.Map(this, ErrorCode);
}

public sealed class CampaignPaginatedResponse : BasePaginatedResponse<CampaignItemResult, CampaignPaginatedResponse>
{
    public override ObjectResult ToActionResult()
        => Success ? new OkObjectResult(this) : CampaignResults.Map(this, ErrorCode);
}

public sealed class CampaignCatalogueResponse : BaseApiResponse<CampaignCatalogueResponse>
{
    public CampaignCatalogueItemResult Data { get; set; }

    public override ObjectResult ToActionResult()
        => Success ? new OkObjectResult(this) : CampaignResults.Map(this, ErrorCode);
}

public sealed class RewardRedemptionResponse : BaseResponse<RewardRedemptionItemResult, RewardRedemptionResponse>
{
    public override ObjectResult ToActionResult()
        => Success ? new OkObjectResult(this) : CampaignResults.Map(this, ErrorCode);
}

public sealed class RewardRedemptionPaginatedResponse : BasePaginatedResponse<RewardRedemptionItemResult, RewardRedemptionPaginatedResponse>
{
    public override ObjectResult ToActionResult()
        => Success ? new OkObjectResult(this) : CampaignResults.Map(this, ErrorCode);
}

public sealed class CampaignRunResponse : BaseApiResponse<CampaignRunResponse>
{
    public CampaignRunResult Data { get; set; }

    public override ObjectResult ToActionResult()
        => Success ? new OkObjectResult(this) : CampaignResults.Map(this, ErrorCode);
}
