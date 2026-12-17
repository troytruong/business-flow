using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.HangFireJobs.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum HangFireCommandHandlerErrorCodes
{
    InternalError = -1,
    ValidationFailed = 1,
    NotFound
}
