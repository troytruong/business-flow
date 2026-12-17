using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.PublicSite.NDISSupportItemPrices.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum NDISSupportItemPriceQueryHandlerErrorCodes
{
    InternalError = -1,
    InvalidSearchCriteria = 1
}
