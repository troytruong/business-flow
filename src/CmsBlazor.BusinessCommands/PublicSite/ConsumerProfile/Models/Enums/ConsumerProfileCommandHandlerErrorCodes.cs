using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.PublicSite.ConsumerProfile.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ConsumerProfileCommandHandlerErrorCodes
{
    InternalError = -1,
    ValidationFailed = 1,
    NotFound
}
