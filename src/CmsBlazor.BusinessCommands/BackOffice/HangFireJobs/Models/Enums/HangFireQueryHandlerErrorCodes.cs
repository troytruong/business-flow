using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.HangFireJobs.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum HangFireQueryHandlerErrorCodes
{
    InternalError = -1,
    ValidationFailed = 1
}
