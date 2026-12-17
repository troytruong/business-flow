using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Security.Interfaces;
using CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.ProductVariant;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.DataExecutionQueries.Repositories.BackOffices;
public sealed class ProductVariantRepository :
BaseRepository<ProductVariantEntity, ProductVariantExecution, BackOfficeIdentityEntity>,
IProductVariantRepository<BackOfficeIdentityEntity>
{
    public ProductVariantRepository(
        IServiceProvider serviceProvider,
        IIdentityContext<BackOfficeIdentityEntity> userIdentityContext,
        CmsDbContext dbContext
        )
        : base(serviceProvider, userIdentityContext, dbContext)
    {
    }

    // Adds the variant, then its attribute values and opening prices linked to it (variant and
    // product ids are set here); the caller saves, inside its own transaction.
    public async Task AddWithValuesAndPricesAsync(
        ProductVariantEntity variant,
        IEnumerable<VariantAttributeValueEntity> values,
        IEnumerable<VariantPriceEntity> prices)
    {
        await AddAsync(variant);

        foreach (var value in values)
        {
            value.VariantId = variant.Id;
            value.ProductId = variant.ProductId;
            await _dataExecution.AddRelatedAsync(value);
        }

        foreach (var price in prices)
        {
            price.VariantId = variant.Id;
            await _dataExecution.AddRelatedAsync(price);
        }
    }

    // Clears the product's current default variant AT ONCE (a conditional update, inside the
    // caller's transaction): at most one default per product (a partial unique index), so it must be
    // gone before the new default is saved -- and the transaction never leaves the product without one.
    public Task ClearDefaultAsync(Guid productId, CancellationToken cancellationToken)
        => _dataExecution.ExecuteUpdateAsync(
            v => v.ProductId == productId && v.IsDefault,
            s => s.SetProperty(v => v.IsDefault, false),
            cancellationToken);

    // Each of the product's variants' attribute values (except `exceptVariantId`'s), keyed by
    // attribute -- what a new or edited variant with values must differ from.
    public async Task<List<Dictionary<Guid, string>>> LoadValueMapsAsync(
        Guid productId,
        Guid? exceptVariantId,
        CancellationToken cancellationToken)
    {
        var variantIds = await Query
            .AsNoTracking()
            .Where(v => v.ProductId == productId && v.Id != exceptVariantId)
            .Select(v => v.Id)
            .ToListAsync(cancellationToken);

        var values = await _context.Set<VariantAttributeValueEntity>()
            .AsNoTracking()
            .Where(v => v.ProductId == productId)
            .Select(v => new { v.VariantId, v.AttributeId, v.Value })
            .ToListAsync(cancellationToken);

        return variantIds
            .Select(id => values.Where(v => v.VariantId == id).ToDictionary(v => v.AttributeId, v => v.Value))
            .ToList();
    }
}
