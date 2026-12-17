using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Responses.DTOs.Transformations;

public static class NDISRegistrationGroupTransformationExtensions
{
    public static NDISRegistrationGroupItemResult ToItemResult(this NDISRegistrationGroupEntity entity)
    {
        return new NDISRegistrationGroupItemResult
        {
            Id = entity.Id,
            RegistrationGroupNumber = entity.RegistrationGroupNumber,
            RegistrationGroupName = entity.RegistrationGroupName,
            CreatedDate = entity.CreatedDate,
            ModifiedDate = entity.ModifiedDate
        };
    }

    public static IQueryable<NDISRegistrationGroupItemResult> ToItemResultQueryable(this IQueryable<NDISRegistrationGroupEntity> queryable)
    {
        return queryable.Select(entity => new NDISRegistrationGroupItemResult
        {
            Id = entity.Id,
            RegistrationGroupNumber = entity.RegistrationGroupNumber,
            RegistrationGroupName = entity.RegistrationGroupName,
            CreatedDate = entity.CreatedDate,
            ModifiedDate = entity.ModifiedDate
        });
    }
}
