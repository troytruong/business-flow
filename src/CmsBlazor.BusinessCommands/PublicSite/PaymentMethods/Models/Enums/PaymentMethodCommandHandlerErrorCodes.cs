using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PaymentMethodCommandHandlerErrorCodes
{
    InternalError = -1,
    ValidationFailed = 1,
    NotFound
}
