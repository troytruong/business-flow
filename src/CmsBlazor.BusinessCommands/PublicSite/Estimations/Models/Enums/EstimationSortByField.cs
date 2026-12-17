using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum EstimationSortByField
{
    CreatedDate,
    ModifiedDate
}
