using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum EstimationQueryHandlerErrorCodes
{
    InternalError = -1,
    InvalidSearchCriteria = 1,
    NotFound
}
