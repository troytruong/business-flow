using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PaymentMethodQueryHandlerErrorCodes
{
    InternalError = -1
}
