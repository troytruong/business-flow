namespace CmsBlazor.Core.Abstracts;

public abstract class BaseResponse<TSealedItemResult, TSealedResponse>
: BaseApiResponse<TSealedResponse>
where TSealedItemResult : BaseItemResult<TSealedItemResult>, new()
where TSealedResponse : BaseResponse<TSealedItemResult, TSealedResponse>, new()
{
    // Public getter so this actually serializes into the JSON response (System.Text.Json skips
    // properties whose getter isn't public); public setter so handlers outside this hierarchy
    // (e.g. BaseHandler.ToResponseAsync) can assign it.
    public TSealedItemResult Data { get; set; } = null;
}
