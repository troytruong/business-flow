using System.Text.Json.Serialization;

namespace CmsBlazor.Security.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CmsExceptionCodes
{
    InternalError = -1
}