using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum NDISRegistrationGroupSortByField
{
    RegistrationGroupNumber,
    RegistrationGroupName,
    CreatedDate,
    ModifiedDate
}
