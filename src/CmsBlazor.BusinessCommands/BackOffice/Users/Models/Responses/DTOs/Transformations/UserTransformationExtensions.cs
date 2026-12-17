using CmsBlazor.Database.BackOfficeIdentity.Entities;

namespace CmsBlazor.BusinessCommands.BackOffice.Users.Models.Responses.DTOs.Transformations;

public static class UserTransformationExtensions
{
    public static UserItemResult ToItemResult(this BackOfficeIdentityEntity entity)
    {
        return new UserItemResult
        {
            Id = entity.Id,
            FullName = entity.FullName,
            Email = entity.Email ?? string.Empty,
            UserName = entity.UserName ?? string.Empty,
            IsDeleted = entity.IsDeleted,
            CreatedDate = entity.CreatedDate,
            ModifiedDate = entity.ModifiedDate,
            Roles = entity.Roles.Select(r => r.Name ?? string.Empty).ToList()
        };
    }

    public static IQueryable<UserItemResult> ToItemResultQueryable(this IQueryable<BackOfficeIdentityEntity> queryable)
    {
        return queryable.Select(entity => new UserItemResult
        {
            Id = entity.Id,
            FullName = entity.FullName,
            Email = entity.Email ?? string.Empty,
            UserName = entity.UserName ?? string.Empty,
            IsDeleted = entity.IsDeleted,
            CreatedDate = entity.CreatedDate,
            ModifiedDate = entity.ModifiedDate,
            Roles = entity.Roles.Select(r => r.Name ?? string.Empty).ToList()
        });
    }
}
