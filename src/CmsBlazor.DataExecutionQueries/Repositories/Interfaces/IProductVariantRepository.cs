using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.ProductVariant;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;

public interface IProductVariantRepository<TUserIdentity> : IBaseRepository<ProductVariantEntity, IProductVariantExecution, TUserIdentity>
    where TUserIdentity : IdentityUser<Guid>
{
    Task AddWithValuesAndPricesAsync(
        ProductVariantEntity variant,
        IEnumerable<VariantAttributeValueEntity> values,
        IEnumerable<VariantPriceEntity> prices);

    Task ClearDefaultAsync(Guid productId, CancellationToken cancellationToken);

    Task<List<Dictionary<Guid, string>>> LoadValueMapsAsync(
        Guid productId,
        Guid? exceptVariantId,
        CancellationToken cancellationToken);
}
