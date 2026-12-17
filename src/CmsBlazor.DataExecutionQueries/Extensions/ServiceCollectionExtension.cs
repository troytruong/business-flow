using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Identity;
using CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
using CmsBlazor.DataExecutionQueries.Repositories.BackOffices;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.BackOffices;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using PublicSites = CmsBlazor.DataExecutionQueries.Repositories.PublicSites;
using PublicSitesUnitOfWorks = CmsBlazor.DataExecutionQueries.UnitOfWorks.PublicSites;

namespace CmsBlazor.DataExecutionQueries.Extensions;
public static class ServiceCollectionExtension
{
    public static void AddPostgresDataExecutionQueries<TIdentityUser>(this IServiceCollection services)
        where TIdentityUser : IdentityUser<Guid>
    {
        if (typeof(TIdentityUser) == typeof(BackOfficeIdentityEntity))
        {
            // Repositories
            services.AddScoped<IPageRepository<BackOfficeIdentityEntity>, PageRepository>();
            services.AddScoped<IFileRepository<BackOfficeIdentityEntity>, FileRepository>();
            services.AddScoped<INDISSupportCategoryRepository<BackOfficeIdentityEntity>, NDISSupportCategoryRepository>();
            services.AddScoped<INDISRegistrationGroupRepository<BackOfficeIdentityEntity>, NDISRegistrationGroupRepository>();
            services.AddScoped<INDISSupportItemRepository<BackOfficeIdentityEntity>, NDISSupportItemRepository>();
            services.AddScoped<INDISSupportItemPriceRepository<BackOfficeIdentityEntity>, NDISSupportItemPriceRepository>();
            services.AddScoped<INDISSupportCatalogueImportRepository<BackOfficeIdentityEntity>, NDISSupportCatalogueImportRepository>();
            services.AddScoped<INDISSupportBudgetTypeRepository<BackOfficeIdentityEntity>, NDISSupportBudgetTypeRepository>();
            services.AddScoped<INDISSupportBudgetTypeCategoryRepository<BackOfficeIdentityEntity>, NDISSupportBudgetTypeCategoryRepository>();
            services.AddScoped<IEstimationSupportItemPriceRepository<BackOfficeIdentityEntity>, EstimationSupportItemPriceRepository>();
            services.AddScoped<IEstimationRepository<BackOfficeIdentityEntity>, EstimationRepository>();
            services.AddScoped<IEstimationExportRepository<BackOfficeIdentityEntity>, EstimationExportRepository>();
            services.AddScoped<IEstimationSharedConsumerRepository<BackOfficeIdentityEntity>, EstimationSharedConsumerRepository>();
            services.AddScoped<IConsumerRepository<BackOfficeIdentityEntity>, ConsumerRepository>();
            services.AddScoped<IConsumerRoleRepository<BackOfficeIdentityEntity>, ConsumerRoleRepository>();
            services.AddScoped<ICreditRepository<BackOfficeIdentityEntity>, CreditRepository>();
            services.AddScoped<ICreditHistoryRepository<BackOfficeIdentityEntity>, CreditHistoryRepository>();
            services.AddScoped<IConsumerAdminContactConsentHistoryRepository<BackOfficeIdentityEntity>, ConsumerAdminContactConsentHistoryRepository>();
            services.AddScoped<IConsumerPrivacyPolicyConsentHistoryRepository<BackOfficeIdentityEntity>, ConsumerPrivacyPolicyConsentHistoryRepository>();
            services.AddScoped<IBackOfficeUserRepository<BackOfficeIdentityEntity>, BackOfficeUserRepository>();
            services.AddScoped<IBackOfficeRoleRepository<BackOfficeIdentityEntity>, BackOfficeRoleRepository>();
            services.AddScoped<IPartnerRepository<BackOfficeIdentityEntity>, PartnerRepository>();
            services.AddScoped<IBudgetRepository<BackOfficeIdentityEntity>, BudgetRepository>();
            services.AddScoped<IBudgetHistoryRepository<BackOfficeIdentityEntity>, BudgetHistoryRepository>();
            services.AddScoped<IProductRepository<BackOfficeIdentityEntity>, ProductRepository>();
            services.AddScoped<ICurrencyRepository<BackOfficeIdentityEntity>, CurrencyRepository>();
            services.AddScoped<IProductTypeRepository<BackOfficeIdentityEntity>, ProductTypeRepository>();
            services.AddScoped<IUnitTypeRepository<BackOfficeIdentityEntity>, UnitTypeRepository>();
            services.AddScoped<IAttributeRepository<BackOfficeIdentityEntity>, AttributeRepository>();
            services.AddScoped<IProductAttributeRepository<BackOfficeIdentityEntity>, ProductAttributeRepository>();
            services.AddScoped<IProductVariantRepository<BackOfficeIdentityEntity>, ProductVariantRepository>();
            services.AddScoped<IVariantAttributeValueRepository<BackOfficeIdentityEntity>, VariantAttributeValueRepository>();
            services.AddScoped<IVariantPriceRepository<BackOfficeIdentityEntity>, VariantPriceRepository>();
            services.AddScoped<IPaymentMethodRepository<BackOfficeIdentityEntity>, PaymentMethodRepository>();
            services.AddScoped<ITransactionRepository<BackOfficeIdentityEntity>, TransactionRepository>();
            services.AddScoped<ITransactionPartyRepository<BackOfficeIdentityEntity>, TransactionPartyRepository>();
            services.AddScoped<ITransactionPaymentRepository<BackOfficeIdentityEntity>, TransactionPaymentRepository>();
            services.AddScoped<ITransactionHistoryRepository<BackOfficeIdentityEntity>, TransactionHistoryRepository>();
            services.AddScoped<ICampaignRepository<BackOfficeIdentityEntity>, CampaignRepository>();
            services.AddScoped<ICampaignStatusHistoryRepository<BackOfficeIdentityEntity>, CampaignStatusHistoryRepository>();
            services.AddScoped<ICampaignRuleRepository<BackOfficeIdentityEntity>, CampaignRuleRepository>();
            services.AddScoped<ICampaignRuleConditionRepository<BackOfficeIdentityEntity>, CampaignRuleConditionRepository>();
            services.AddScoped<ICampaignRewardEventRepository<BackOfficeIdentityEntity>, CampaignRewardEventRepository>();
            services.AddScoped<ICampaignTriggerEventRepository<BackOfficeIdentityEntity>, CampaignTriggerEventRepository>();
            services.AddScoped<ICampaignTriggerCursorRepository<BackOfficeIdentityEntity>, CampaignTriggerCursorRepository>();
            services.AddScoped<IRewardRedemptionRepository<BackOfficeIdentityEntity>, RewardRedemptionRepository>();
            // UnitOfWorks
            services.AddScoped<IBackOfficeUnitOfWork<BackOfficeIdentityEntity>, BackOfficeUnitOfWork>();
            services.AddScoped<IConsumerUnitOfWork<BackOfficeIdentityEntity>, ConsumerUnitOfWork>();
            services.AddScoped<ICmsUnitOfWork<BackOfficeIdentityEntity>, CmsUnitOfWork>();
        }
        else
        {
            // Repositories
            services.AddScoped<IPageRepository<ConsumerIdentityEntity>, PublicSites.PageRepository>();
            services.AddScoped<IFileRepository<ConsumerIdentityEntity>, PublicSites.FileRepository>();
            services.AddScoped<INDISSupportCategoryRepository<ConsumerIdentityEntity>, PublicSites.NDISSupportCategoryRepository>();
            services.AddScoped<INDISRegistrationGroupRepository<ConsumerIdentityEntity>, PublicSites.NDISRegistrationGroupRepository>();
            services.AddScoped<INDISSupportItemRepository<ConsumerIdentityEntity>, PublicSites.NDISSupportItemRepository>();
            services.AddScoped<INDISSupportItemPriceRepository<ConsumerIdentityEntity>, PublicSites.NDISSupportItemPriceRepository>();
            services.AddScoped<INDISSupportCatalogueImportRepository<ConsumerIdentityEntity>, PublicSites.NDISSupportCatalogueImportRepository>();
            services.AddScoped<INDISSupportBudgetTypeRepository<ConsumerIdentityEntity>, PublicSites.NDISSupportBudgetTypeRepository>();
            services.AddScoped<INDISSupportBudgetTypeCategoryRepository<ConsumerIdentityEntity>, PublicSites.NDISSupportBudgetTypeCategoryRepository>();
            services.AddScoped<IEstimationSupportItemPriceRepository<ConsumerIdentityEntity>, PublicSites.EstimationSupportItemPriceRepository>();
            services.AddScoped<IEstimationRepository<ConsumerIdentityEntity>, PublicSites.EstimationRepository>();
            services.AddScoped<IEstimationExportRepository<ConsumerIdentityEntity>, PublicSites.EstimationExportRepository>();
            services.AddScoped<IEstimationSharedConsumerRepository<ConsumerIdentityEntity>, PublicSites.EstimationSharedConsumerRepository>();
            services.AddScoped<IConsumerRepository<ConsumerIdentityEntity>, PublicSites.ConsumerRepository>();
            services.AddScoped<IConsumerRoleRepository<ConsumerIdentityEntity>, PublicSites.ConsumerRoleRepository>();
            services.AddScoped<ICreditRepository<ConsumerIdentityEntity>, PublicSites.CreditRepository>();
            services.AddScoped<ICreditHistoryRepository<ConsumerIdentityEntity>, PublicSites.CreditHistoryRepository>();
            services.AddScoped<IPaymentMethodRepository<ConsumerIdentityEntity>, PublicSites.PaymentMethodRepository>();
            services.AddScoped<ITransactionRepository<ConsumerIdentityEntity>, PublicSites.TransactionRepository>();
            services.AddScoped<ITransactionPartyRepository<ConsumerIdentityEntity>, PublicSites.TransactionPartyRepository>();
            services.AddScoped<ITransactionPaymentRepository<ConsumerIdentityEntity>, PublicSites.TransactionPaymentRepository>();
            services.AddScoped<ITransactionHistoryRepository<ConsumerIdentityEntity>, PublicSites.TransactionHistoryRepository>();
            services.AddScoped<ICampaignRepository<ConsumerIdentityEntity>, PublicSites.CampaignRepository>();
            services.AddScoped<ICampaignStatusHistoryRepository<ConsumerIdentityEntity>, PublicSites.CampaignStatusHistoryRepository>();
            services.AddScoped<ICampaignRuleRepository<ConsumerIdentityEntity>, PublicSites.CampaignRuleRepository>();
            services.AddScoped<ICampaignRuleConditionRepository<ConsumerIdentityEntity>, PublicSites.CampaignRuleConditionRepository>();
            services.AddScoped<ICampaignRewardEventRepository<ConsumerIdentityEntity>, PublicSites.CampaignRewardEventRepository>();
            services.AddScoped<ICampaignTriggerEventRepository<ConsumerIdentityEntity>, PublicSites.CampaignTriggerEventRepository>();
            services.AddScoped<ICampaignTriggerCursorRepository<ConsumerIdentityEntity>, PublicSites.CampaignTriggerCursorRepository>();
            services.AddScoped<IRewardRedemptionRepository<ConsumerIdentityEntity>, PublicSites.RewardRedemptionRepository>();
            services.AddScoped<IBudgetRepository<ConsumerIdentityEntity>, PublicSites.BudgetRepository>();
            services.AddScoped<IBudgetHistoryRepository<ConsumerIdentityEntity>, PublicSites.BudgetHistoryRepository>();
            services.AddScoped<IProductRepository<ConsumerIdentityEntity>, PublicSites.ProductRepository>();
            services.AddScoped<ICurrencyRepository<ConsumerIdentityEntity>, PublicSites.CurrencyRepository>();
            services.AddScoped<IProductTypeRepository<ConsumerIdentityEntity>, PublicSites.ProductTypeRepository>();
            services.AddScoped<IUnitTypeRepository<ConsumerIdentityEntity>, PublicSites.UnitTypeRepository>();
            services.AddScoped<IAttributeRepository<ConsumerIdentityEntity>, PublicSites.AttributeRepository>();
            services.AddScoped<IProductAttributeRepository<ConsumerIdentityEntity>, PublicSites.ProductAttributeRepository>();
            services.AddScoped<IProductVariantRepository<ConsumerIdentityEntity>, PublicSites.ProductVariantRepository>();
            services.AddScoped<IVariantAttributeValueRepository<ConsumerIdentityEntity>, PublicSites.VariantAttributeValueRepository>();
            services.AddScoped<IVariantPriceRepository<ConsumerIdentityEntity>, PublicSites.VariantPriceRepository>();
            // UnitOfWorks
            services.AddScoped<IConsumerUnitOfWork<ConsumerIdentityEntity>, PublicSitesUnitOfWorks.ConsumerUnitOfWork>();
            services.AddScoped<ICmsUnitOfWork<ConsumerIdentityEntity>, PublicSitesUnitOfWorks.CmsUnitOfWork>();
        }
    }
}