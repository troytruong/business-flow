using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.PublicSite.NDISSupportCategories.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum NDISSupportCategoryQueryHandlerErrorCodes
{
    InternalError = -1,
    InvalidSearchCriteria = 1
}
