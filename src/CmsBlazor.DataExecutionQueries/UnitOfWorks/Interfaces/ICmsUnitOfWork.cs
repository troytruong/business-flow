using CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
public interface ICmsUnitOfWork<TUserIdentity>
where TUserIdentity : IdentityUser<Guid>
{
    IPageRepository<TUserIdentity> PageRepository { get; }
    IFileRepository<TUserIdentity> FileRepository { get; }
    INDISSupportCategoryRepository<TUserIdentity> NDISSupportCategoryRepository { get; }
    INDISRegistrationGroupRepository<TUserIdentity> NDISRegistrationGroupRepository { get; }
    INDISSupportItemRepository<TUserIdentity> NDISSupportItemRepository { get; }
    INDISSupportItemPriceRepository<TUserIdentity> NDISSupportItemPriceRepository { get; }
    INDISSupportCatalogueImportRepository<TUserIdentity> NDISSupportCatalogueImportRepository { get; }
    INDISSupportBudgetTypeRepository<TUserIdentity> NDISSupportBudgetTypeRepository { get; }
    INDISSupportBudgetTypeCategoryRepository<TUserIdentity> NDISSupportBudgetTypeCategoryRepository { get; }
    IEstimationSupportItemPriceRepository<TUserIdentity> EstimationSupportItemPriceRepository { get; }
    IEstimationRepository<TUserIdentity> EstimationRepository { get; }
    IEstimationExportRepository<TUserIdentity> EstimationExportRepository { get; }
    IEstimationSharedConsumerRepository<TUserIdentity> EstimationSharedConsumerRepository { get; }
    IBudgetRepository<TUserIdentity> BudgetRepository { get; }
    IBudgetHistoryRepository<TUserIdentity> BudgetHistoryRepository { get; }
    IProductRepository<TUserIdentity> ProductRepository { get; }
    ICurrencyRepository<TUserIdentity> CurrencyRepository { get; }
    IProductTypeRepository<TUserIdentity> ProductTypeRepository { get; }
    IUnitTypeRepository<TUserIdentity> UnitTypeRepository { get; }
    IAttributeRepository<TUserIdentity> AttributeRepository { get; }
    IProductAttributeRepository<TUserIdentity> ProductAttributeRepository { get; }
    IProductVariantRepository<TUserIdentity> ProductVariantRepository { get; }
    IVariantAttributeValueRepository<TUserIdentity> VariantAttributeValueRepository { get; }
    IVariantPriceRepository<TUserIdentity> VariantPriceRepository { get; }
    ICreditRepository<TUserIdentity> CreditRepository { get; }
    ICreditHistoryRepository<TUserIdentity> CreditHistoryRepository { get; }
    IPaymentMethodRepository<TUserIdentity> PaymentMethodRepository { get; }
    ITransactionRepository<TUserIdentity> TransactionRepository { get; }
    ITransactionPartyRepository<TUserIdentity> TransactionPartyRepository { get; }
    ITransactionPaymentRepository<TUserIdentity> TransactionPaymentRepository { get; }
    ITransactionHistoryRepository<TUserIdentity> TransactionHistoryRepository { get; }
    ICampaignRepository<TUserIdentity> CampaignRepository { get; }
    ICampaignStatusHistoryRepository<TUserIdentity> CampaignStatusHistoryRepository { get; }
    ICampaignRuleRepository<TUserIdentity> CampaignRuleRepository { get; }
    ICampaignRuleConditionRepository<TUserIdentity> CampaignRuleConditionRepository { get; }
    ICampaignRewardEventRepository<TUserIdentity> CampaignRewardEventRepository { get; }
    ICampaignTriggerEventRepository<TUserIdentity> CampaignTriggerEventRepository { get; }
    ICampaignTriggerCursorRepository<TUserIdentity> CampaignTriggerCursorRepository { get; }
    IRewardRedemptionRepository<TUserIdentity> RewardRedemptionRepository { get; }

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
    Task ExecuteInTransactionAsync(Func<ICmsUnitOfWork<TUserIdentity>, CancellationToken, Task> action, CancellationToken cancellationToken = default);
    Task<T> ExecuteInTransactionAsync<T>(Func<ICmsUnitOfWork<TUserIdentity>, CancellationToken, Task<T>> action, CancellationToken cancellationToken = default);
}