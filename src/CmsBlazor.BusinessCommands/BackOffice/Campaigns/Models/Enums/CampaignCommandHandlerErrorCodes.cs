using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CampaignCommandHandlerErrorCodes
{
    InternalError = -1,
    ValidationFailed = 1,
    NotFound,
    // Only a campaign's funder commits its budget: activating and resuming are theirs.
    Forbidden
}
