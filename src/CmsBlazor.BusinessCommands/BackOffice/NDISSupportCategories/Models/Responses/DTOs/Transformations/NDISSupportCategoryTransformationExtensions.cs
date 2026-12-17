using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.Models.Responses.DTOs.Transformations;

public static class NDISSupportCategoryTransformationExtensions
{
    // Callers that materialize the entity (as opposed to ToItemResultQueryable's projection) must
    // .Include(e => e.NDISSupportBudgetType) first, or SupportBudgetTypeName comes back empty even
    // for a category whose SupportBudgetCode is actually set.
    public static NDISSupportCategoryItemResult ToItemResult(this NDISSupportCategoryEntity entity)
    {
        return new NDISSupportCategoryItemResult
        {
            Id = entity.Id,
            SupportCategoryNumber = entity.SupportCategoryNumber,
            SupportCategoryName = entity.SupportCategoryName,
            SupportCategoryNamePace = entity.SupportCategoryNamePace,
            SupportBudgetCode = entity.SupportBudgetCode,
            SupportBudgetTypeName = entity.NDISSupportBudgetType != null ? entity.NDISSupportBudgetType.Name : string.Empty,
            CreatedDate = entity.CreatedDate,
            ModifiedDate = entity.ModifiedDate
        };
    }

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
