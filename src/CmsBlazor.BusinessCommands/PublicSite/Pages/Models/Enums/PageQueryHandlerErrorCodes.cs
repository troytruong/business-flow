using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.PublicSite.Pages.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PageQueryHandlerErrorCodes
{
    InternalError = -1,
    InvalidSearchCriteria = 1,
    QueryExecutionFailed,
    NotFound
}