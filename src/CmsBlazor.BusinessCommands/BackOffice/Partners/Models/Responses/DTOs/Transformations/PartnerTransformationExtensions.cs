using CmsBlazor.Database.BackOfficeIdentity.Entities;

namespace CmsBlazor.BusinessCommands.BackOffice.Partners.Models.Responses.DTOs.Transformations;

public static class PartnerTransformationExtensions
{
    public static PartnerItemResult ToItemResult(this PartnerEntity entity)
    {
        return new PartnerItemResult
        {
            Id = entity.Id,
            PartnerId = entity.PartnerId,
            PublicKeyPem = entity.PublicKeyPem,
            Name = entity.Name,
            Scopes = entity.Scopes,
            IsActive = entity.IsActive,
            CreatedDate = entity.CreatedDate,
            ModifiedDate = entity.ModifiedDate
        };
    }

    public static IQueryable<PartnerItemResult> ToItemResultQueryable(this IQueryable<PartnerEntity> queryable)
    {
        return queryable.Select(entity => new PartnerItemResult
        {
            Id = entity.Id,
            PartnerId = entity.PartnerId,
            PublicKeyPem = entity.PublicKeyPem,
            Name = entity.Name,
            Scopes = entity.Scopes,
            IsActive = entity.IsActive,
            CreatedDate = entity.CreatedDate,
            ModifiedDate = entity.ModifiedDate
        });
    }

    // The one-time credential reveal — only call from Create/Rotate handlers.
    public static PartnerCredentialItemResult ToCredentialItemResult(this PartnerEntity entity)
    {
        return new PartnerCredentialItemResult
        {
            Id = entity.Id,
            PartnerId = entity.PartnerId,
            PartnerSignature = entity.PartnerSignature,
            PublicKeyPem = entity.PublicKeyPem,
            CreatedDate = entity.CreatedDate,
            ModifiedDate = entity.ModifiedDate
        };
    }
}
