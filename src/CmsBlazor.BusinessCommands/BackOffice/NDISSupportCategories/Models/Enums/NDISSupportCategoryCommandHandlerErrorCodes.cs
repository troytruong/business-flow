using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum NDISSupportCategoryCommandHandlerErrorCodes
{
    InternalError = -1,
    ValidationFailed = 1,
    CreationFailed,
    UpdateFailed,
    DeletionFailed,
    NotFound
}
