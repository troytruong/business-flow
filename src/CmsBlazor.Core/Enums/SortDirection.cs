using System.Text.Json.Serialization;

namespace CmsBlazor.Core.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum SortDirection
{
    Ascending,
    Descending
}