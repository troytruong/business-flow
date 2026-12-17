using CmsBlazor.Core.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.Database.BackOfficeIdentity.Entities;

public class BackOfficeIdentityEntity : IdentityUser<Guid>, IEntityIdentifier, ISoftDeletable
{
    public string FullName { get; set; } = string.Empty;
    public DateTime CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTime? ModifiedDate { get; set; }
    public Guid? ModifiedBy { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }

    public ICollection<BackOfficeRoleEntity> Roles { get; set; } = new List<BackOfficeRoleEntity>();
}
