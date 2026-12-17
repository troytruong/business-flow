using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CreditCommandHandlerErrorCodes
{
    InternalError = -1,
    ValidationFailed = 1,
    NotFound
}
