using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CampaignSortByField
{
    Code,
    Name,
    StartsAt,
    CreatedDate,
    ModifiedDate
}
