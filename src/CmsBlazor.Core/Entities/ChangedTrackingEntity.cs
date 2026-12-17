using CmsBlazor.Core.Abstracts;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.Core.Entities;

public class ChangedTrackingEntity : BaseEntity
{
    public Guid EntityId { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public string TableName { get; set; } = string.Empty;
    public EntityState ChangeType { get; set; }
    public string OriginalValues { get; set; }
    public string ChangedValues { get; set; }
    public Guid? ChangedBy { get; set; }
}
