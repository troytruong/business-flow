using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.Partners.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PartnerQueryHandlerErrorCodes
{
    InternalError = -1,
    InvalidSearchCriteria = 1,
    QueryExecutionFailed,
    NotFound
}
