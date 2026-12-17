using Microsoft.Extensions.DependencyInjection;
using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.Exceptions;
using CmsBlazor.Security.Interfaces;
using CmsBlazor.DataExecutionQueries.Repositories.Interfaces;

namespace CmsBlazor.DataExecutionQueries.UnitOfWorks.BackOffices;
public sealed class CmsUnitOfWork: BaseUnitOfWork<CmsDbContext, BackOfficeIdentityEntity>,
    ICmsUnitOfWork<BackOfficeIdentityEntity>
{
    public IPageRepository<BackOfficeIdentityEntity> PageRepository { get; }
    public IFileRepository<BackOfficeIdentityEntity> FileRepository { get; }
    public INDISSupportCategoryRepository<BackOfficeIdentityEntity> NDISSupportCategoryRepository { get; }
    public INDISRegistrationGroupRepository<BackOfficeIdentityEntity> NDISRegistrationGroupRepository { get; }
    public INDISSupportItemRepository<BackOfficeIdentityEntity> NDISSupportItemRepository { get; }
    public INDISSupportItemPriceRepository<BackOfficeIdentityEntity> NDISSupportItemPriceRepository { get; }
    public INDISSupportCatalogueImportRepository<BackOfficeIdentityEntity> NDISSupportCatalogueImportRepository { get; }
    public INDISSupportBudgetTypeRepository<BackOfficeIdentityEntity> NDISSupportBudgetTypeRepository { get; }
    public INDISSupportBudgetTypeCategoryRepository<BackOfficeIdentityEntity> NDISSupportBudgetTypeCategoryRepository { get; }
    public IEstimationSupportItemPriceRepository<BackOfficeIdentityEntity> EstimationSupportItemPriceRepository { get; }
    public IEstimationRepository<BackOfficeIdentityEntity> EstimationRepository { get; }
    public IEstimationExportRepository<BackOfficeIdentityEntity> EstimationExportRepository { get; }
    public IEstimationSharedConsumerRepository<BackOfficeIdentityEntity> EstimationSharedConsumerRepository { get; }
    public IBudgetRepository<BackOfficeIdentityEntity> BudgetRepository { get; }
    public IBudgetHistoryRepository<BackOfficeIdentityEntity> BudgetHistoryRepository { get; }
    public IProductRepository<BackOfficeIdentityEntity> ProductRepository { get; }
    public ICurrencyRepository<BackOfficeIdentityEntity> CurrencyRepository { get; }
    public IProductTypeRepository<BackOfficeIdentityEntity> ProductTypeRepository { get; }
    public IUnitTypeRepository<BackOfficeIdentityEntity> UnitTypeRepository { get; }
    public IAttributeRepository<BackOfficeIdentityEntity> AttributeRepository { get; }
    public IProductAttributeRepository<BackOfficeIdentityEntity> ProductAttributeRepository { get; }
    public IProductVariantRepository<BackOfficeIdentityEntity> ProductVariantRepository { get; }
    public IVariantAttributeValueRepository<BackOfficeIdentityEntity> VariantAttributeValueRepository { get; }
    public IVariantPriceRepository<BackOfficeIdentityEntity> VariantPriceRepository { get; }
    public ICreditRepository<BackOfficeIdentityEntity> CreditRepository { get; }
    public ICreditHistoryRepository<BackOfficeIdentityEntity> CreditHistoryRepository { get; }
    public IPaymentMethodRepository<BackOfficeIdentityEntity> PaymentMethodRepository { get; }
    public ITransactionRepository<BackOfficeIdentityEntity> TransactionRepository { get; }
    public ITransactionPartyRepository<BackOfficeIdentityEntity> TransactionPartyRepository { get; }
    public ITransactionPaymentRepository<BackOfficeIdentityEntity> TransactionPaymentRepository { get; }
    public ITransactionHistoryRepository<BackOfficeIdentityEntity> TransactionHistoryRepository { get; }
    public ICampaignRepository<BackOfficeIdentityEntity> CampaignRepository { get; }
    public ICampaignStatusHistoryRepository<BackOfficeIdentityEntity> CampaignStatusHistoryRepository { get; }
    public ICampaignRuleRepository<BackOfficeIdentityEntity> CampaignRuleRepository { get; }
    public ICampaignRuleConditionRepository<BackOfficeIdentityEntity> CampaignRuleConditionRepository { get; }
    public ICampaignRewardEventRepository<BackOfficeIdentityEntity> CampaignRewardEventRepository { get; }
    public ICampaignTriggerEventRepository<BackOfficeIdentityEntity> CampaignTriggerEventRepository { get; }
    public ICampaignTriggerCursorRepository<BackOfficeIdentityEntity> CampaignTriggerCursorRepository { get; }
    public IRewardRedemptionRepository<BackOfficeIdentityEntity> RewardRedemptionRepository { get; }

    public CmsUnitOfWork(
        IServiceProvider serviceProvider,
        CmsDbContext dbContext,
        IIdentityContext<BackOfficeIdentityEntity> userIdentityContext): base(dbContext, userIdentityContext)
    {
        #region Repositories
        PageRepository = serviceProvider.GetRequiredService<IPageRepository<BackOfficeIdentityEntity>>();
        FileRepository = serviceProvider.GetRequiredService<IFileRepository<BackOfficeIdentityEntity>>();
        NDISSupportCategoryRepository = serviceProvider.GetRequiredService<INDISSupportCategoryRepository<BackOfficeIdentityEntity>>();
        NDISRegistrationGroupRepository = serviceProvider.GetRequiredService<INDISRegistrationGroupRepository<BackOfficeIdentityEntity>>();
        NDISSupportItemRepository = serviceProvider.GetRequiredService<INDISSupportItemRepository<BackOfficeIdentityEntity>>();
        NDISSupportItemPriceRepository = serviceProvider.GetRequiredService<INDISSupportItemPriceRepository<BackOfficeIdentityEntity>>();
        NDISSupportCatalogueImportRepository = serviceProvider.GetRequiredService<INDISSupportCatalogueImportRepository<BackOfficeIdentityEntity>>();
        NDISSupportBudgetTypeRepository = serviceProvider.GetRequiredService<INDISSupportBudgetTypeRepository<BackOfficeIdentityEntity>>();
        NDISSupportBudgetTypeCategoryRepository = serviceProvider.GetRequiredService<INDISSupportBudgetTypeCategoryRepository<BackOfficeIdentityEntity>>();
        EstimationSupportItemPriceRepository = serviceProvider.GetRequiredService<IEstimationSupportItemPriceRepository<BackOfficeIdentityEntity>>();
        EstimationRepository = serviceProvider.GetRequiredService<IEstimationRepository<BackOfficeIdentityEntity>>();
        EstimationExportRepository = serviceProvider.GetRequiredService<IEstimationExportRepository<BackOfficeIdentityEntity>>();
        EstimationSharedConsumerRepository = serviceProvider.GetRequiredService<IEstimationSharedConsumerRepository<BackOfficeIdentityEntity>>();
        BudgetRepository = serviceProvider.GetRequiredService<IBudgetRepository<BackOfficeIdentityEntity>>();
        BudgetHistoryRepository = serviceProvider.GetRequiredService<IBudgetHistoryRepository<BackOfficeIdentityEntity>>();
        ProductRepository = serviceProvider.GetRequiredService<IProductRepository<BackOfficeIdentityEntity>>();
        CurrencyRepository = serviceProvider.GetRequiredService<ICurrencyRepository<BackOfficeIdentityEntity>>();
        ProductTypeRepository = serviceProvider.GetRequiredService<IProductTypeRepository<BackOfficeIdentityEntity>>();
        UnitTypeRepository = serviceProvider.GetRequiredService<IUnitTypeRepository<BackOfficeIdentityEntity>>();
        AttributeRepository = serviceProvider.GetRequiredService<IAttributeRepository<BackOfficeIdentityEntity>>();
        ProductAttributeRepository = serviceProvider.GetRequiredService<IProductAttributeRepository<BackOfficeIdentityEntity>>();
        ProductVariantRepository = serviceProvider.GetRequiredService<IProductVariantRepository<BackOfficeIdentityEntity>>();
        VariantAttributeValueRepository = serviceProvider.GetRequiredService<IVariantAttributeValueRepository<BackOfficeIdentityEntity>>();
        VariantPriceRepository = serviceProvider.GetRequiredService<IVariantPriceRepository<BackOfficeIdentityEntity>>();
        CreditRepository = serviceProvider.GetRequiredService<ICreditRepository<BackOfficeIdentityEntity>>();
        CreditHistoryRepository = serviceProvider.GetRequiredService<ICreditHistoryRepository<BackOfficeIdentityEntity>>();
        PaymentMethodRepository = serviceProvider.GetRequiredService<IPaymentMethodRepository<BackOfficeIdentityEntity>>();
        TransactionRepository = serviceProvider.GetRequiredService<ITransactionRepository<BackOfficeIdentityEntity>>();
        TransactionPartyRepository = serviceProvider.GetRequiredService<ITransactionPartyRepository<BackOfficeIdentityEntity>>();
        TransactionPaymentRepository = serviceProvider.GetRequiredService<ITransactionPaymentRepository<BackOfficeIdentityEntity>>();
        TransactionHistoryRepository = serviceProvider.GetRequiredService<ITransactionHistoryRepository<BackOfficeIdentityEntity>>();
        CampaignRepository = serviceProvider.GetRequiredService<ICampaignRepository<BackOfficeIdentityEntity>>();
        CampaignStatusHistoryRepository = serviceProvider.GetRequiredService<ICampaignStatusHistoryRepository<BackOfficeIdentityEntity>>();
        CampaignRuleRepository = serviceProvider.GetRequiredService<ICampaignRuleRepository<BackOfficeIdentityEntity>>();
        CampaignRuleConditionRepository = serviceProvider.GetRequiredService<ICampaignRuleConditionRepository<BackOfficeIdentityEntity>>();
        CampaignRewardEventRepository = serviceProvider.GetRequiredService<ICampaignRewardEventRepository<BackOfficeIdentityEntity>>();
        CampaignTriggerEventRepository = serviceProvider.GetRequiredService<ICampaignTriggerEventRepository<BackOfficeIdentityEntity>>();
        CampaignTriggerCursorRepository = serviceProvider.GetRequiredService<ICampaignTriggerCursorRepository<BackOfficeIdentityEntity>>();
        RewardRedemptionRepository = serviceProvider.GetRequiredService<IRewardRedemptionRepository<BackOfficeIdentityEntity>>();
        #endregion
    }

    public async Task ExecuteInTransactionAsync(Func<ICmsUnitOfWork<BackOfficeIdentityEntity>, CancellationToken, Task> action, CancellationToken cancellationToken = default)
    {
        await ExecuteInTransactionAsync<Task>(async (uow, ct) =>
        {
            await action(uow, ct);
            return Task.CompletedTask;
        }, cancellationToken);
    }

    public async Task<T> ExecuteInTransactionAsync<T>(Func<ICmsUnitOfWork<BackOfficeIdentityEntity>, CancellationToken, Task<T>> action, CancellationToken cancellationToken = default)
    {
        if (!typeof(ICmsUnitOfWork<BackOfficeIdentityEntity>).IsInterface)
        {
            throw new InvalidOperationException($"The unit of work type must be an interface");
        }

        if (!typeof(ICmsUnitOfWork<BackOfficeIdentityEntity>).IsAssignableFrom(this.GetType()))
        {
            throw new InvalidOperationException($"The unit of work type must implement ICmsUnitOfWork<BackOfficeIdentityEntity>");
        }

        try
        {
            return await base.ExecuteInTransactionAsync<CmsUnitOfWork, T>(action, cancellationToken);
        }
        catch (Exception ex)
        {
            throw new RepositoryException("An error occurred while executing the transaction.", ex);
        }
    }
}
