using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.PublicSite.Campaigns.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum MyCampaignQueryHandlerErrorCodes
{
    InternalError = -1
}
