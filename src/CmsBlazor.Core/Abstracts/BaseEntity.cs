using CmsBlazor.Core.Interfaces;

namespace CmsBlazor.Core.Abstracts;

public abstract class BaseEntity : IEntityIdentifier
{
    public Guid Id { get; set; }
    public DateTime CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTime? ModifiedDate { get; set; }
    public Guid? ModifiedBy { get; set; }

    protected BaseEntity()
    {
    }
}
