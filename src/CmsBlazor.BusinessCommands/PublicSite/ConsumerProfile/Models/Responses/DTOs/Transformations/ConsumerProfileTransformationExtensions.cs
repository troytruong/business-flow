using CmsBlazor.Database.ConsumerIdentity.Entities;

namespace CmsBlazor.BusinessCommands.PublicSite.ConsumerProfile.Models.Responses.DTOs.Transformations;

public static class ConsumerProfileTransformationExtensions
{
    public static ConsumerProfileItemResult ToItemResult(this ConsumerIdentityEntity entity)
    {
        return new ConsumerProfileItemResult
        {
            Id = entity.Id,
            ClientId = entity.ClientId,
            FullName = entity.FullName,
            Email = entity.Email ?? string.Empty,
            CreatedDate = entity.CreatedDate,
            ModifiedDate = entity.ModifiedDate
        };
    }
}
