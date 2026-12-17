using Microsoft.Extensions.DependencyInjection;
using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.DataExecutionQueries.Exceptions;
using CmsBlazor.Security.Interfaces;
using CmsBlazor.DataExecutionQueries.Repositories.Interfaces;

namespace CmsBlazor.DataExecutionQueries.UnitOfWorks.PublicSites;
public sealed class CmsUnitOfWork: BaseUnitOfWork<CmsDbContext, ConsumerIdentityEntity>,
    ICmsUnitOfWork<ConsumerIdentityEntity>
{
    public IPageRepository<ConsumerIdentityEntity> PageRepository { get; }
    public IFileRepository<ConsumerIdentityEntity> FileRepository { get; }
    public INDISSupportCategoryRepository<ConsumerIdentityEntity> NDISSupportCategoryRepository { get; }
    public INDISRegistrationGroupRepository<ConsumerIdentityEntity> NDISRegistrationGroupRepository { get; }
    public INDISSupportItemRepository<ConsumerIdentityEntity> NDISSupportItemRepository { get; }
    public INDISSupportItemPriceRepository<ConsumerIdentityEntity> NDISSupportItemPriceRepository { get; }
    public INDISSupportCatalogueImportRepository<ConsumerIdentityEntity> NDISSupportCatalogueImportRepository { get; }
    public INDISSupportBudgetTypeRepository<ConsumerIdentityEntity> NDISSupportBudgetTypeRepository { get; }
    public INDISSupportBudgetTypeCategoryRepository<ConsumerIdentityEntity> NDISSupportBudgetTypeCategoryRepository { get; }
    public IEstimationSupportItemPriceRepository<ConsumerIdentityEntity> EstimationSupportItemPriceRepository { get; }
    public IEstimationRepository<ConsumerIdentityEntity> EstimationRepository { get; }
    public IEstimationExportRepository<ConsumerIdentityEntity> EstimationExportRepository { get; }
    public IEstimationSharedConsumerRepository<ConsumerIdentityEntity> EstimationSharedConsumerRepository { get; }
    public IBudgetRepository<ConsumerIdentityEntity> BudgetRepository { get; }
    public IBudgetHistoryRepository<ConsumerIdentityEntity> BudgetHistoryRepository { get; }
    public IProductRepository<ConsumerIdentityEntity> ProductRepository { get; }
    public ICurrencyRepository<ConsumerIdentityEntity> CurrencyRepository { get; }
    public IProductTypeRepository<ConsumerIdentityEntity> ProductTypeRepository { get; }
    public IUnitTypeRepository<ConsumerIdentityEntity> UnitTypeRepository { get; }
    public IAttributeRepository<ConsumerIdentityEntity> AttributeRepository { get; }
    public IProductAttributeRepository<ConsumerIdentityEntity> ProductAttributeRepository { get; }
    public IProductVariantRepository<ConsumerIdentityEntity> ProductVariantRepository { get; }
    public IVariantAttributeValueRepository<ConsumerIdentityEntity> VariantAttributeValueRepository { get; }
    public IVariantPriceRepository<ConsumerIdentityEntity> VariantPriceRepository { get; }
    public ICreditRepository<ConsumerIdentityEntity> CreditRepository { get; }
    public ICreditHistoryRepository<ConsumerIdentityEntity> CreditHistoryRepository { get; }
    public IPaymentMethodRepository<ConsumerIdentityEntity> PaymentMethodRepository { get; }
    public ITransactionRepository<ConsumerIdentityEntity> TransactionRepository { get; }
    public ITransactionPartyRepository<ConsumerIdentityEntity> TransactionPartyRepository { get; }
    public ITransactionPaymentRepository<ConsumerIdentityEntity> TransactionPaymentRepository { get; }
    public ITransactionHistoryRepository<ConsumerIdentityEntity> TransactionHistoryRepository { get; }
    public ICampaignRepository<ConsumerIdentityEntity> CampaignRepository { get; }
    public ICampaignStatusHistoryRepository<ConsumerIdentityEntity> CampaignStatusHistoryRepository { get; }
    public ICampaignRuleRepository<ConsumerIdentityEntity> CampaignRuleRepository { get; }
    public ICampaignRuleConditionRepository<ConsumerIdentityEntity> CampaignRuleConditionRepository { get; }
    public ICampaignRewardEventRepository<ConsumerIdentityEntity> CampaignRewardEventRepository { get; }
    public ICampaignTriggerEventRepository<ConsumerIdentityEntity> CampaignTriggerEventRepository { get; }
    public ICampaignTriggerCursorRepository<ConsumerIdentityEntity> CampaignTriggerCursorRepository { get; }
    public IRewardRedemptionRepository<ConsumerIdentityEntity> RewardRedemptionRepository { get; }

    public CmsUnitOfWork(
        IServiceProvider serviceProvider,
        CmsDbContext dbContext,
        IIdentityContext<ConsumerIdentityEntity> userIdentityContext): base(dbContext, userIdentityContext)
    {
        #region Repositories
        PageRepository = serviceProvider.GetRequiredService<IPageRepository<ConsumerIdentityEntity>>();
        FileRepository = serviceProvider.GetRequiredService<IFileRepository<ConsumerIdentityEntity>>();
        NDISSupportCategoryRepository = serviceProvider.GetRequiredService<INDISSupportCategoryRepository<ConsumerIdentityEntity>>();
        NDISRegistrationGroupRepository = serviceProvider.GetRequiredService<INDISRegistrationGroupRepository<ConsumerIdentityEntity>>();
        NDISSupportItemRepository = serviceProvider.GetRequiredService<INDISSupportItemRepository<ConsumerIdentityEntity>>();
        NDISSupportItemPriceRepository = serviceProvider.GetRequiredService<INDISSupportItemPriceRepository<ConsumerIdentityEntity>>();
        NDISSupportCatalogueImportRepository = serviceProvider.GetRequiredService<INDISSupportCatalogueImportRepository<ConsumerIdentityEntity>>();
        NDISSupportBudgetTypeRepository = serviceProvider.GetRequiredService<INDISSupportBudgetTypeRepository<ConsumerIdentityEntity>>();
        NDISSupportBudgetTypeCategoryRepository = serviceProvider.GetRequiredService<INDISSupportBudgetTypeCategoryRepository<ConsumerIdentityEntity>>();
        EstimationSupportItemPriceRepository = serviceProvider.GetRequiredService<IEstimationSupportItemPriceRepository<ConsumerIdentityEntity>>();
        EstimationRepository = serviceProvider.GetRequiredService<IEstimationRepository<ConsumerIdentityEntity>>();
        EstimationExportRepository = serviceProvider.GetRequiredService<IEstimationExportRepository<ConsumerIdentityEntity>>();
        EstimationSharedConsumerRepository = serviceProvider.GetRequiredService<IEstimationSharedConsumerRepository<ConsumerIdentityEntity>>();
        BudgetRepository = serviceProvider.GetRequiredService<IBudgetRepository<ConsumerIdentityEntity>>();
        BudgetHistoryRepository = serviceProvider.GetRequiredService<IBudgetHistoryRepository<ConsumerIdentityEntity>>();
        ProductRepository = serviceProvider.GetRequiredService<IProductRepository<ConsumerIdentityEntity>>();
        CurrencyRepository = serviceProvider.GetRequiredService<ICurrencyRepository<ConsumerIdentityEntity>>();
        ProductTypeRepository = serviceProvider.GetRequiredService<IProductTypeRepository<ConsumerIdentityEntity>>();
        UnitTypeRepository = serviceProvider.GetRequiredService<IUnitTypeRepository<ConsumerIdentityEntity>>();
        AttributeRepository = serviceProvider.GetRequiredService<IAttributeRepository<ConsumerIdentityEntity>>();
        ProductAttributeRepository = serviceProvider.GetRequiredService<IProductAttributeRepository<ConsumerIdentityEntity>>();
        ProductVariantRepository = serviceProvider.GetRequiredService<IProductVariantRepository<ConsumerIdentityEntity>>();
        VariantAttributeValueRepository = serviceProvider.GetRequiredService<IVariantAttributeValueRepository<ConsumerIdentityEntity>>();
        VariantPriceRepository = serviceProvider.GetRequiredService<IVariantPriceRepository<ConsumerIdentityEntity>>();
        CreditRepository = serviceProvider.GetRequiredService<ICreditRepository<ConsumerIdentityEntity>>();
        CreditHistoryRepository = serviceProvider.GetRequiredService<ICreditHistoryRepository<ConsumerIdentityEntity>>();
        PaymentMethodRepository = serviceProvider.GetRequiredService<IPaymentMethodRepository<ConsumerIdentityEntity>>();
        TransactionRepository = serviceProvider.GetRequiredService<ITransactionRepository<ConsumerIdentityEntity>>();
        TransactionPartyRepository = serviceProvider.GetRequiredService<ITransactionPartyRepository<ConsumerIdentityEntity>>();
        TransactionPaymentRepository = serviceProvider.GetRequiredService<ITransactionPaymentRepository<ConsumerIdentityEntity>>();
        TransactionHistoryRepository = serviceProvider.GetRequiredService<ITransactionHistoryRepository<ConsumerIdentityEntity>>();
        CampaignRepository = serviceProvider.GetRequiredService<ICampaignRepository<ConsumerIdentityEntity>>();
        CampaignStatusHistoryRepository = serviceProvider.GetRequiredService<ICampaignStatusHistoryRepository<ConsumerIdentityEntity>>();
        CampaignRuleRepository = serviceProvider.GetRequiredService<ICampaignRuleRepository<ConsumerIdentityEntity>>();
        CampaignRuleConditionRepository = serviceProvider.GetRequiredService<ICampaignRuleConditionRepository<ConsumerIdentityEntity>>();
        CampaignRewardEventRepository = serviceProvider.GetRequiredService<ICampaignRewardEventRepository<ConsumerIdentityEntity>>();
        CampaignTriggerEventRepository = serviceProvider.GetRequiredService<ICampaignTriggerEventRepository<ConsumerIdentityEntity>>();
        CampaignTriggerCursorRepository = serviceProvider.GetRequiredService<ICampaignTriggerCursorRepository<ConsumerIdentityEntity>>();
        RewardRedemptionRepository = serviceProvider.GetRequiredService<IRewardRedemptionRepository<ConsumerIdentityEntity>>();
        #endregion
    }

    public async Task ExecuteInTransactionAsync(Func<ICmsUnitOfWork<ConsumerIdentityEntity>, CancellationToken, Task> action, CancellationToken cancellationToken = default)
    {
        await ExecuteInTransactionAsync<Task>(async (uow, ct) =>
        {
            await action(uow, ct);
            return Task.CompletedTask;
        }, cancellationToken);
    }

    public async Task<T> ExecuteInTransactionAsync<T>(Func<ICmsUnitOfWork<ConsumerIdentityEntity>, CancellationToken, Task<T>> action, CancellationToken cancellationToken = default)
    {
        if (!typeof(ICmsUnitOfWork<ConsumerIdentityEntity>).IsInterface)
        {
            throw new InvalidOperationException($"The unit of work type must be an interface");
        }

        if (!typeof(ICmsUnitOfWork<ConsumerIdentityEntity>).IsAssignableFrom(this.GetType()))
        {
            throw new InvalidOperationException($"The unit of work type must implement ICmsUnitOfWork<ConsumerIdentity>");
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
