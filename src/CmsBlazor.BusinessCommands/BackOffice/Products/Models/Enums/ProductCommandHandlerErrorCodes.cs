using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ProductCommandHandlerErrorCodes
{
    InternalError = -1,
    ValidationFailed = 1,
    NotFound
}
