using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum NDISSupportCatalogueImportCommandHandlerErrorCodes
{
    InternalError = -1,
    ValidationFailed = 1,
    CreationFailed,
    NotFound
}
