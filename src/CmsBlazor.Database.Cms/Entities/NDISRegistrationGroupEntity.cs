using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;

namespace CmsBlazor.Database.Cms.Entities;

// NDIS Support Catalogue — REGISTRATION_GROUP. See NDIS-Support-Catalogue-2024-25-ER-diagram.mmd.
// Independently assigned from NDISSupportCategory — most registration groups span several
// categories, so a support item's category can't be inferred from its registration group.
public class NDISRegistrationGroupEntity : BaseEntity, ISoftDeletable
{
    // 4-digit code, e.g. "0107". Leading zeros are significant — stored as a string, not an int.
    public string RegistrationGroupNumber { get; set; } = string.Empty;

    public string RegistrationGroupName { get; set; } = string.Empty;

    public ICollection<NDISSupportItemEntity> NDISSupportItems { get; set; } = new List<NDISSupportItemEntity>();

    // ISoftDeletable
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }
}
