using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.Partners.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PartnerCommandHandlerErrorCodes
{
    InternalError = -1,
    ValidationFailed = 1,
    CreationFailed,
    UpdateFailed,
    DeletionFailed,
    NotFound
}
