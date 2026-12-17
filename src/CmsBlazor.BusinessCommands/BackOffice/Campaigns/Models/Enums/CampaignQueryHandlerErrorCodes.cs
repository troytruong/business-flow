using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CampaignQueryHandlerErrorCodes
{
    InternalError = -1,
    NotFound = 1
}
