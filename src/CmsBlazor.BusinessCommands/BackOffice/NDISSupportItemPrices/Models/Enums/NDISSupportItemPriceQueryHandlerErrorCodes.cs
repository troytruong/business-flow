using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum NDISSupportItemPriceQueryHandlerErrorCodes
{
    InternalError = -1,
    InvalidSearchCriteria = 1,
    NotFound
}
