namespace CmsBlazor.Core.Abstracts;
public abstract class BaseItemResult<TSealedItemResult>
where TSealedItemResult : BaseItemResult<TSealedItemResult>, new()
{
    public Guid Id { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime? ModifiedDate { get; set; }
}