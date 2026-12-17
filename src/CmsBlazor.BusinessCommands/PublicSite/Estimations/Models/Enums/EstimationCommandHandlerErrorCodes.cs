using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum EstimationCommandHandlerErrorCodes
{
    InternalError = -1,
    ValidationFailed = 1,
    NotFound,
    ExportFailed
}
