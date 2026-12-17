using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum NDISSupportCatalogueImportQueryHandlerErrorCodes
{
    InternalError = -1,
    InvalidSearchCriteria = 1,
    NotFound
}
