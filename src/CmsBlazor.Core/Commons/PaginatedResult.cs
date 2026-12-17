using CmsBlazor.Core.Abstracts;

namespace CmsBlazor.Core.Commons;

public sealed class PaginatedResult<TSealedItemResult>
where TSealedItemResult : BaseItemResult<TSealedItemResult>, new()
{
    public IList<TSealedItemResult> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int TotalFilteredCount { get; set; }
}
