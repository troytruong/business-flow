using CmsBlazor.Core.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.Database.ConsumerIdentity.Entities;

public class ConsumerRoleEntity : IdentityRole<Guid>, IEntityIdentifier, ISoftDeletable
{
    public DateTime CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTime? ModifiedDate { get; set; }
    public Guid? ModifiedBy { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }

    public ICollection<ConsumerIdentityEntity> Users { get; set; } = new List<ConsumerIdentityEntity>();
}
