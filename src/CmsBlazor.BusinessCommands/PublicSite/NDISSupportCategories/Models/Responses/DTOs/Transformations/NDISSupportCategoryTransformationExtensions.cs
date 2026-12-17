using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.BusinessCommands.PublicSite.NDISSupportCategories.Models.Responses.DTOs.Transformations;

public static class NDISSupportCategoryTransformationExtensions
{
    public static IQueryable<NDISSupportCategoryItemResult> ToItemResultQueryable(this IQueryable<NDISSupportCategoryEntity> queryable)
    {
        return queryable.Select(entity => new NDISSupportCategoryItemResult
        {
            Id = entity.Id,
            SupportCategoryNumber = entity.SupportCategoryNumber,
            SupportCategoryName = entity.SupportCategoryName,
            SupportCategoryNamePace = entity.SupportCategoryNamePace,
            SupportBudgetCode = entity.SupportBudgetCode,
            SupportBudgetTypeName = entity.NDISSupportBudgetType != null ? entity.NDISSupportBudgetType.Name : string.Empty,
            CreatedDate = entity.CreatedDate,
            ModifiedDate = entity.ModifiedDate
        });
    }
}
