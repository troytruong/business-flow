using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.Partners.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PartnerSortByField
{
    PartnerId,
    Name,
    CreatedDate,
    ModifiedDate
}
