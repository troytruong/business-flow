using System.Text.Json.Serialization;
using CmsBlazor.Core.Converters;
using CmsBlazor.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.Core.Abstracts;

public abstract class BaseApiResponse<TSealedResponse> : IApiResponse
where TSealedResponse : BaseApiResponse<TSealedResponse>, new()
{
    // See EnumBaseTypeJsonConverter's own comment -- without this, every concrete error-code
    // enum's own [JsonConverter(typeof(JsonStringEnumConverter))] is silently ignored because
    // this property's declared type is the abstract System.Enum, not that concrete type.
    [JsonConverter(typeof(EnumBaseTypeJsonConverter))]
    public Enum ErrorCode { get; protected set; }
    public bool Success { get; protected set; }
    public string Message { get; protected set; }

    public abstract ObjectResult ToActionResult();

    public virtual TSealedResponse Ok(string message = null)
    {
        Success = true;
        Message = message;
        return this as TSealedResponse;
    }

    public virtual TSealedResponse Fail(string message, Enum errorCode = null)
    {
        Success = false;
        Message = message;
        if (errorCode != null)
            ErrorCode = errorCode;
        return this as TSealedResponse;
    }
}
