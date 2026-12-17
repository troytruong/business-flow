using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.Users.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum UserSortByField
{
    FullName,
    Email,
    CreatedDate,
    ModifiedDate
}
