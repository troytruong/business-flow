using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum NDISSupportItemQueryHandlerErrorCodes
{
    InternalError = -1,
    InvalidSearchCriteria = 1,
    NotFound
}
