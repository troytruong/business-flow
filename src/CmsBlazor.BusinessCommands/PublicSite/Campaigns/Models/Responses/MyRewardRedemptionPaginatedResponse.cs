using CmsBlazor.BusinessCommands.PublicSite.Campaigns.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BusinessCommands.PublicSite.Campaigns.Models.Responses;

public sealed class MyRewardRedemptionPaginatedResponse : BasePaginatedResponse<MyRewardRedemptionItemResult, MyRewardRedemptionPaginatedResponse>
{
    public override ObjectResult ToActionResult()
        => Success ? new OkObjectResult(this) : new ObjectResult(this) { StatusCode = 520 };
}
