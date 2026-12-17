using CmsBlazor.Core.Commons;

namespace CmsBlazor.Core.Abstracts;

public abstract class BasePaginatedResponse<TSealedItemResult, TSealedPaginatedResponse>
: BaseApiResponse<TSealedPaginatedResponse>
where TSealedItemResult : BaseItemResult<TSealedItemResult>, new()
where TSealedPaginatedResponse : BasePaginatedResponse<TSealedItemResult, TSealedPaginatedResponse>, new()
{
    // See BaseResponse.Data — public getter so this actually serializes; public setter so
    // handlers outside this hierarchy (e.g. BasePaginatedHandler) can assign it.
    public PaginatedResult<TSealedItemResult> Data { get; set; } = null;
}
