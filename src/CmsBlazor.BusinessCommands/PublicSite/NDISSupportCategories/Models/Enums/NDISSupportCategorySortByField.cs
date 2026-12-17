using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.PublicSite.NDISSupportCategories.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum NDISSupportCategorySortByField
{
    SupportCategoryNumber,
    SupportCategoryName,
    CreatedDate,
    ModifiedDate
}
