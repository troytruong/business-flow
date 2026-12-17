using System.Text.Json;
using System.Text.Json.Serialization;

namespace CmsBlazor.Core.Converters;

// BaseApiResponse<T>.ErrorCode is declared as the abstract System.Enum, not a concrete enum type
// -- it has to be, since every *Response subclass plugs in its own error-code enum
// (EstimationCommandHandlerErrorCodes, PageCommandHandlerErrorCodes, etc.) and the base class
// can't know which. System.Text.Json resolves a converter from a property's DECLARED type, not
// the boxed value's runtime type, so without this a non-null ErrorCode serialized "{}" on the
// wire (System.Enum's own public surface is empty) instead of the concrete enum's own
// [JsonConverter(typeof(JsonStringEnumConverter))] output (e.g. "NotFound") -- every WebUI call
// site that deserializes a failure response's body (PublicSiteApiClient.
// DeclineEstimationInviteAsync/ReadEstimationActionResultAsync and siblings, all of which type
// ErrorCode as plain string on their side) threw a JsonException the first time a real failure
// response actually reached one, rather than only on success. Re-dispatching serialization
// through value.GetType() is what picks up the concrete enum's own converter correctly.
public sealed class EnumBaseTypeJsonConverter : JsonConverter<Enum>
{
    public override void Write(Utf8JsonWriter writer, Enum value, JsonSerializerOptions options)
    {
        JsonSerializer.Serialize(writer, value, value.GetType(), options);
    }

    // BaseApiResponse<T> is an API OUTPUT envelope only -- nothing in this codebase ever
    // deserializes a JSON body back into one (requests use their own separate *Request DTOs), so
    // there's no concrete target type to reconstruct an Enum from here.
    public override Enum Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        throw new NotSupportedException($"{nameof(EnumBaseTypeJsonConverter)} does not support deserialization -- {typeToConvert} is a response-only envelope.");
    }
}
