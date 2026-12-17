using System.Linq.Expressions;
using CmsBlazor.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Core.Extensions;

namespace CmsBlazor.Database.Cms.DbContexts;

public class CmsDbContext : DbContext, IDbContext
{
    public CmsDbContext(DbContextOptions<CmsDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("cms");
        
        modelBuilder.Entity<PageEntity>(entity =>
        {
            entity.ToTable("Pages");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Slug).IsUnique();
            entity.Property(e => e.Title).IsRequired().HasMaxLength(500);
            entity.Property(e => e.Slug).IsRequired().HasMaxLength(500);
            entity.Property(e => e.Content).IsRequired();
        });

        modelBuilder.Entity<NDISSupportCategoryEntity>(entity =>
        {
            entity.ToTable("NDISSupportCategories");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.SupportCategoryNumber).IsUnique();
            entity.Property(e => e.SupportCategoryName).IsRequired().HasMaxLength(256);
            entity.Property(e => e.SupportCategoryNamePace).IsRequired().HasMaxLength(256);

            entity.HasOne(e => e.NDISSupportBudgetType)
                .WithMany()
                .HasForeignKey(e => e.SupportBudgetCode)
                .HasPrincipalKey(t => t.Code)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<NDISRegistrationGroupEntity>(entity =>
        {
            entity.ToTable("NDISRegistrationGroups");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.RegistrationGroupNumber).IsUnique();
            entity.Property(e => e.RegistrationGroupNumber).IsRequired().HasMaxLength(10);
            entity.Property(e => e.RegistrationGroupName).IsRequired().HasMaxLength(256);
        });

        modelBuilder.Entity<NDISSupportItemEntity>(entity =>
        {
            entity.ToTable("NDISSupportItems");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.SupportItemNumber).IsUnique();
            entity.Property(e => e.SupportItemNumber).IsRequired().HasMaxLength(64);
            entity.Property(e => e.SupportItemName).IsRequired().HasMaxLength(500);
            entity.Property(e => e.Type).HasMaxLength(100);

            entity.HasOne(e => e.NDISRegistrationGroup)
                .WithMany(g => g.NDISSupportItems)
                .HasForeignKey(e => e.NDISRegistrationGroupId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.NDISSupportCategory)
                .WithMany(c => c.NDISSupportItems)
                .HasForeignKey(e => e.NDISSupportCategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<NDISSupportItemPriceEntity>(entity =>
        {
            entity.ToTable("NDISSupportItemPrices");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.NDISSupportItemId, e.Jurisdiction }).IsUnique();
            entity.Property(e => e.PriceLimit).HasColumnType("numeric(10,2)");

            entity.HasOne(e => e.NDISSupportItem)
                .WithMany(i => i.Prices)
                .HasForeignKey(e => e.NDISSupportItemId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<NDISSupportBudgetTypeEntity>(entity =>
        {
            entity.ToTable("NDISSupportBudgetTypes");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Code).IsUnique();
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Description).IsRequired().HasMaxLength(500);
        });

        modelBuilder.Entity<NDISSupportBudgetTypeCategoryEntity>(entity =>
        {
            entity.ToTable("NDISSupportBudgetTypeCategories");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.SupportBudgetCode, e.SupportCategoryNumber }).IsUnique();

            entity.HasOne(e => e.NDISSupportBudgetType)
                .WithMany(t => t.Categories)
                .HasForeignKey(e => e.SupportBudgetCode)
                .HasPrincipalKey(t => t.Code)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<FileEntity>(entity =>
        {
            entity.ToTable("Files");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.BlobName).IsUnique();
            entity.Property(e => e.FileName).IsRequired().HasMaxLength(500);
            entity.Property(e => e.ContentType).IsRequired().HasMaxLength(256);
            entity.Property(e => e.BlobName).IsRequired().HasMaxLength(256);
        });

        modelBuilder.Entity<EstimationEntity>(entity =>
        {
            entity.ToTable("Estimations");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.OwnerFullName).IsRequired().HasMaxLength(256);
            entity.Property(e => e.OwnerEmail).IsRequired().HasMaxLength(256);
            entity.Property(e => e.AliasName).HasMaxLength(200);
            entity.HasIndex(e => e.OwnerId);
        });

        modelBuilder.Entity<EstimationSupportItemPriceEntity>(entity =>
        {
            entity.ToTable("EstimationSupportItemPrices");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.SupportItemNumber).IsRequired().HasMaxLength(64);
            entity.Property(e => e.PriceLimit).HasColumnType("numeric(10,2)");
            entity.Property(e => e.Quantity).HasColumnType("numeric(10,2)");
            entity.Property(e => e.Subtotal).HasColumnType("numeric(12,2)");

            entity.HasOne(e => e.Estimation)
                .WithMany(x => x.EstimationSupportItemPrices)
                .HasForeignKey(e => e.EstimationId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.LiveNDISSupportItemPrice)
                .WithMany()
                .HasForeignKey(e => e.LiveNDISSupportItemPriceId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<EstimationSharedConsumerEntity>(entity =>
        {
            entity.ToTable("EstimationSharedConsumers");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ConsumerFullName).IsRequired().HasMaxLength(256);
            entity.Property(e => e.ConsumerEmail).IsRequired().HasMaxLength(256);
            // Unique by email, not ConsumerId -- ConsumerId is null for a pending invite (see
            // EstimationSharedConsumerEntity), and Postgres treats every NULL as distinct in a
            // unique index, so a ConsumerId-based constraint wouldn't stop the same email being
            // invited twice while still pending. Email covers both pending and resolved rows, and
            // is also the safety net ShareConsumerToEstimationCommandHandler's app-level duplicate
            // check relies on.
            entity.HasIndex(e => new { e.EstimationId, e.ConsumerEmail }).IsUnique();

            // Looked up by DeclineEstimationSharingCommandHandler -- an anonymous request bearing
            // only this token, so the lookup needs to be indexed the same as any other credential
            // lookup. Nullable (see EstimationSharedConsumerEntity's comment) -- Postgres treats
            // every NULL as distinct in a unique index, so the many resolved/never-invited rows with
            // no token don't collide with each other.
            entity.Property(e => e.InviteToken).HasMaxLength(64);
            entity.HasIndex(e => e.InviteToken).IsUnique();

            entity.HasOne(e => e.Estimation)
                .WithMany(x => x.SharedConsumers)
                .HasForeignKey(e => e.EstimationId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<EstimationExportEntity>(entity =>
        {
            entity.ToTable("EstimationExports");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.EstimationId).IsUnique();
            entity.Property(e => e.FileName).IsRequired().HasMaxLength(500);
            entity.Property(e => e.ContentType).IsRequired().HasMaxLength(256);
            entity.Property(e => e.BlobName).IsRequired().HasMaxLength(256);
            entity.Property(e => e.ErrorMessage).HasMaxLength(4000);

            entity.HasOne(e => e.Estimation)
                .WithMany()
                .HasForeignKey(e => e.EstimationId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<NDISSupportCatalogueImportEntity>(entity =>
        {
            entity.ToTable("NDISSupportCatalogueImports");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.BlobName).IsUnique();
            entity.Property(e => e.FileName).IsRequired().HasMaxLength(500);
            entity.Property(e => e.ContentType).IsRequired().HasMaxLength(256);
            entity.Property(e => e.BlobName).IsRequired().HasMaxLength(256);
            entity.Property(e => e.ErrorMessage).HasMaxLength(4000);
        });

        // ── Money: transactions, payment methods and both parties' balances ──────────────────
        // All here in cms_blazor, the neutral middle ground between back-office admins
        // (cms_backoffice) and consumers (cms_consumer): a deposit changes the payer's balance, the
        // recipient's balance and the transaction rows, and only one database can make that a
        // single atomic transaction. Every party id is therefore a plain id qualified by its
        // PartyType, never a foreign key.

        modelBuilder.Entity<CreditEntity>(entity =>
        {
            // The CHECKs are a last line of defence behind the conditional updates in
            // PartyLedgerExtensions: no code path should ever reach them.
            entity.ToTable("Credits", t =>
            {
                t.HasCheckConstraint("CK_Credits_Reserved_NonNegative", "\"Reserved\" >= 0");
                t.HasCheckConstraint("CK_Credits_Balance_CoversReserved", "\"Balance\" >= \"Reserved\"");
                // Credits are only ever a consumer's; a back-office user's balance is their budget.
                t.HasCheckConstraint("CK_Credits_OwnerType_Consumer", "\"OwnerType\" = 'Consumer'");
            });
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Balance).HasPrecision(18, 2);
            entity.Property(e => e.Reserved).HasPrecision(18, 2);
            // Exactly one CURRENT balance row per owner -- PartyLedgerExtensions upserts against
            // this, never blind-inserts. Id-leading, like every party index here: rows are looked up
            // by owner id. No foreign key: the owner is in an identity database, and handlers check
            // they exist first.
            entity.HasIndex(e => new { e.OwnerId, e.OwnerType }).IsUnique();
        });

        modelBuilder.Entity<CreditHistoryEntity>(entity =>
        {
            entity.ToTable("CreditHistories");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Amount).HasPrecision(18, 2);
            entity.Property(e => e.BalanceAfter).HasPrecision(18, 2);
            entity.Property(e => e.Reason).HasMaxLength(512);
            entity.HasIndex(e => e.CreditId);
            entity.HasIndex(e => e.TransactionId);
            entity.HasOne(e => e.Credit)
                .WithMany(c => c.Histories)
                .HasForeignKey(e => e.CreditId)
                .OnDelete(DeleteBehavior.Cascade);
            // Every credit movement is a transaction's -- and a ledger row outlives nothing it
            // points at: transactions are never deleted.
            entity.HasOne(e => e.Transaction)
                .WithMany()
                .HasForeignKey(e => e.TransactionId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PaymentMethodEntity>(entity =>
        {
            entity.ToTable("PaymentMethods");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.DisplayName).HasMaxLength(256);
            // Id-leading: callers always know whose methods they want, and look them up by owner id.
            // No foreign key -- the owner lives in one of the two identity databases.
            entity.HasIndex(e => new { e.OwnerId, e.OwnerType });
        });

        modelBuilder.Entity<TransactionEntity>(entity =>
        {
            entity.ToTable("Transactions");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Quantity).HasPrecision(18, 2);
            entity.Property(e => e.Amount).HasPrecision(18, 2);
            // Answers "what transactions settle this estimation?" -- the pair is the lookup key,
            // since an id is only meaningful qualified by the table it came from.
            entity.HasIndex(e => new { e.ReferenceEntityType, e.ReferenceEntityId });
            entity.HasIndex(e => e.Status);
            // The catalogue snapshot -- copies, never foreign keys.
            entity.Property(e => e.ProductCode).HasMaxLength(64);
            entity.Property(e => e.ProductName).HasMaxLength(256);
            entity.Property(e => e.ProductTypeCode).HasMaxLength(64);
            entity.Property(e => e.ProductTypeName).HasMaxLength(256);
            entity.Property(e => e.VariantCode).HasMaxLength(64);
            entity.Property(e => e.VariantName).HasMaxLength(256);
            entity.Property(e => e.VariantAttributes).HasColumnType("jsonb");
            entity.Property(e => e.UnitTypeCode).HasMaxLength(64);
            entity.Property(e => e.UnitTypeName).HasMaxLength(256);
            entity.Property(e => e.UnitPrice).HasPrecision(18, 2);
            entity.Property(e => e.CurrencyCode).HasMaxLength(16);
        });

        modelBuilder.Entity<TransactionPartyEntity>(entity =>
        {
            entity.ToTable("TransactionParties");
            entity.HasKey(e => e.Id);
            // Optional: value from outside the system (an owner's budget deposit, a consumer's own
            // money buying credits) has no From party.
            entity.Property(e => e.FromPartyFullName).HasMaxLength(256);
            // Optional: a purchase has no recipient -- the credits it spends are consumed.
            entity.Property(e => e.ToPartyFullName).HasMaxLength(256);
            // Exactly one party-pair per transaction.
            entity.HasIndex(e => e.TransactionId).IsUnique();
            // Id-leading, unlike Transactions' {ReferenceEntityType, ReferenceEntityId}:
            // GetTransactionsQueryHandler filters by a party id ALONE (matching either side), so a
            // type-leading index could not serve it.
            entity.HasIndex(e => new { e.FromPartyId, e.FromPartyType });
            entity.HasIndex(e => new { e.ToPartyId, e.ToPartyType });
            entity.HasOne(e => e.Transaction)
                .WithOne(t => t.TransactionParty)
                .HasForeignKey<TransactionPartyEntity>(e => e.TransactionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TransactionPaymentEntity>(entity =>
        {
            // A Budget payment has no payment method; every other kind has one.
            entity.ToTable("TransactionPayments", t => t.HasCheckConstraint(
                "CK_TransactionPayments_Budget_HasNoMethod",
                "(\"PaymentType\" = 'Budget') = (\"PaymentMethodId\" IS NULL)"));
            entity.HasKey(e => e.Id);
            // Exactly one settlement per transaction.
            entity.HasIndex(e => e.TransactionId).IsUnique();
            entity.HasIndex(e => e.PaymentMethodId);
            entity.HasIndex(e => new { e.PayerId, e.PayerType });
            entity.HasOne(e => e.Transaction)
                .WithOne(t => t.TransactionPayment)
                .HasForeignKey<TransactionPaymentEntity>(e => e.TransactionId)
                .OnDelete(DeleteBehavior.Cascade);
            // Restrict: a payment method is soft-deleted, never removed, precisely so settled
            // payments stay readable -- see PaymentMethodEntity.
            entity.HasOne(e => e.PaymentMethod)
                .WithMany(p => p.TransactionPayments)
                .HasForeignKey(e => e.PaymentMethodId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<TransactionHistoryEntity>(entity =>
        {
            entity.ToTable("TransactionHistories");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.TransactionId);
            entity.HasOne(e => e.Transaction)
                .WithMany(t => t.Histories)
                .HasForeignKey(e => e.TransactionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<BudgetEntity>(entity =>
        {
            // Same CHECKs as Credits.
            entity.ToTable("Budgets", t =>
            {
                t.HasCheckConstraint("CK_Budgets_Reserved_NonNegative", "\"Reserved\" >= 0");
                t.HasCheckConstraint("CK_Budgets_Balance_CoversReserved", "\"Balance\" >= \"Reserved\"");
                // Budgets are only ever a back-office user's; a consumer's balance is a Credits row.
                t.HasCheckConstraint("CK_Budgets_OwnerType_BackOfficeUser", "\"OwnerType\" = 'BackOfficeUser'");
                // A currency is only ever removed from a budget while it's empty -- see BudgetEntity.
                t.HasCheckConstraint("CK_Budgets_Removed_IsEmpty", "NOT \"IsDeleted\" OR (\"Balance\" = 0 AND \"Reserved\" = 0)");
            });
            entity.HasKey(e => e.Id);
            entity.Property(e => e.CurrencyCode).IsRequired().HasMaxLength(16);
            entity.Property(e => e.Balance).HasPrecision(18, 2);
            entity.Property(e => e.Reserved).HasPrecision(18, 2);
            // Exactly one balance per owner per currency; same reasoning as Credits. Deliberately NOT
            // filtered on IsDeleted: a removed currency's row is restored when it's added back, never
            // duplicated, so its ledger stays in one place.
            entity.HasIndex(e => new { e.OwnerId, e.OwnerType, e.CurrencyCode }).IsUnique();
        });

        modelBuilder.Entity<BudgetHistoryEntity>(entity =>
        {
            entity.ToTable("BudgetHistories");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Amount).HasPrecision(18, 2);
            entity.Property(e => e.BalanceAfter).HasPrecision(18, 2);
            entity.Property(e => e.Reason).IsRequired().HasMaxLength(512);
            entity.HasIndex(e => e.BudgetId);
            entity.HasIndex(e => e.TransactionId);
            entity.HasOne(e => e.Budget)
                .WithMany(b => b.Histories)
                .HasForeignKey(e => e.BudgetId)
                .OnDelete(DeleteBehavior.Cascade);
            // Every budget movement is a transaction's, like every credit movement.
            entity.HasOne(e => e.Transaction)
                .WithMany()
                .HasForeignKey(e => e.TransactionId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // ── The product catalogue: currencies and units (master data), product types (one of each),
        //    attributes, products, their variants, attribute values and prices. A purchase is a
        //    transaction that snapshots what it bought -- nothing in the money tables points in here. ──

        modelBuilder.Entity<CurrencyEntity>(entity =>
        {
            entity.ToTable("Currencies");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Code).IsRequired().HasMaxLength(16);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(128);
            entity.Property(e => e.Symbol).HasMaxLength(8);
            entity.HasIndex(e => e.Code).IsUnique();
            // Exactly ONE internal currency -- the one consumers' Credits hold.
            entity.HasIndex(e => e.IsInternal)
                .IsUnique()
                .HasFilter("\"IsInternal\"")
                .HasDatabaseName("IX_Currencies_Internal");
        });

        modelBuilder.Entity<ProductTypeEntity>(entity =>
        {
            entity.ToTable("ProductTypes");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Code).IsRequired().HasMaxLength(64);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(256);
            entity.Property(e => e.Description).HasMaxLength(2048);
            entity.HasIndex(e => e.Code).IsUnique();
            entity.HasOne(e => e.UnitType)
                .WithMany()
                .HasForeignKey(e => e.UnitTypeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<UnitTypeEntity>(entity =>
        {
            entity.ToTable("UnitTypes");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Code).IsRequired().HasMaxLength(64);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(256);
            entity.HasIndex(e => e.Code).IsUnique();
        });

        modelBuilder.Entity<AttributeEntity>(entity =>
        {
            entity.ToTable("Attributes");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Code).IsRequired().HasMaxLength(64);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(256);
            entity.HasIndex(e => e.Code).IsUnique();
        });

        modelBuilder.Entity<ProductEntity>(entity =>
        {
            entity.ToTable("Products");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Code).IsRequired().HasMaxLength(64);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(256);
            entity.Property(e => e.Description).HasMaxLength(2048);
            // How code finds a product -- see ProductCodes.
            entity.HasIndex(e => e.Code).IsUnique();
            entity.HasOne(e => e.ProductType)
                .WithMany()
                .HasForeignKey(e => e.ProductTypeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ProductAttributeEntity>(entity =>
        {
            entity.ToTable("ProductAttributes");
            entity.HasKey(e => e.Id);
            // Each attribute once per product -- and the target of VariantAttributeValues'
            // (ProductId, AttributeId) foreign key.
            entity.HasAlternateKey(e => new { e.ProductId, e.AttributeId });
            entity.HasOne(e => e.Product)
                .WithMany(p => p.Attributes)
                .HasForeignKey(e => e.ProductId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.Attribute)
                .WithMany()
                .HasForeignKey(e => e.AttributeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ProductVariantEntity>(entity =>
        {
            entity.ToTable("ProductVariants");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Code).IsRequired().HasMaxLength(64);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(256);
            entity.HasIndex(e => new { e.ProductId, e.Code }).IsUnique();
            // Exactly ONE default variant per product.
            entity.HasIndex(e => e.ProductId)
                .IsUnique()
                .HasFilter("\"IsDefault\"")
                .HasDatabaseName("IX_ProductVariants_ProductId_Default");
            // The target of VariantAttributeValues' (VariantId, ProductId) foreign key.
            entity.HasAlternateKey(e => new { e.Id, e.ProductId });
            entity.HasOne(e => e.Product)
                .WithMany(p => p.Variants)
                .HasForeignKey(e => e.ProductId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<VariantAttributeValueEntity>(entity =>
        {
            entity.ToTable("VariantAttributeValues");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Value).IsRequired().HasMaxLength(512);
            entity.HasIndex(e => new { e.VariantId, e.AttributeId }).IsUnique();
            entity.HasOne(e => e.Variant)
                .WithMany(v => v.AttributeValues)
                .HasForeignKey(e => new { e.VariantId, e.ProductId })
                .HasPrincipalKey(v => new { v.Id, v.ProductId })
                .OnDelete(DeleteBehavior.Cascade);
            // Only an attribute assigned to the variant's own product -- and Restrict, so an
            // attribute can't be removed from a product while a variant still has a value for it.
            entity.HasOne<ProductAttributeEntity>()
                .WithMany()
                .HasForeignKey(e => new { e.ProductId, e.AttributeId })
                .HasPrincipalKey(pa => new { pa.ProductId, pa.AttributeId })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.Attribute)
                .WithMany()
                .HasForeignKey(e => e.AttributeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<VariantPriceEntity>(entity =>
        {
            entity.ToTable("VariantPrices", t =>
                t.HasCheckConstraint("CK_VariantPrices_Amount_Positive", "\"Amount\" > 0"));
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Amount).HasPrecision(18, 2);
            // At most ONE current price per variant PER CURRENCY: two concurrent price changes can't
            // both leave an open row -- the second one's insert fails and rolls back.
            entity.HasIndex(e => new { e.VariantId, e.CurrencyId })
                .IsUnique()
                .HasFilter("\"EffectiveTo\" IS NULL")
                .HasDatabaseName("IX_VariantPrices_VariantId_CurrencyId_Current");
            // Each currency's price history, newest first.
            entity.HasIndex(e => new { e.VariantId, e.CurrencyId, e.EffectiveFrom });
            entity.HasOne(e => e.Variant)
                .WithMany(v => v.Prices)
                .HasForeignKey(e => e.VariantId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.Currency)
                .WithMany()
                .HasForeignKey(e => e.CurrencyId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // ── Campaigns: rules, conditions, reward events, trigger events, redemptions ──
        modelBuilder.Entity<CampaignEntity>(entity =>
        {
            entity.ToTable("Campaigns", t =>
            {
                // A campaign's funder is always a back-office account -- see CampaignEntity.
                t.HasCheckConstraint("CK_Campaigns_FunderType_BackOfficeUser", "\"FunderType\" = 'BackOfficeUser'");
                t.HasCheckConstraint("CK_Campaigns_MaxRedemptions_Positive", "\"MaxRedemptions\" IS NULL OR \"MaxRedemptions\" > 0");
                // The limit's gate: the counter never goes below zero or past the limit.
                t.HasCheckConstraint("CK_Campaigns_IssuedRedemptions_WithinLimit",
                    "\"IssuedRedemptions\" >= 0 AND (\"MaxRedemptions\" IS NULL OR \"IssuedRedemptions\" <= \"MaxRedemptions\")");
                t.HasCheckConstraint("CK_Campaigns_EndsAt_AfterStartsAt", "\"EndsAt\" IS NULL OR \"EndsAt\" > \"StartsAt\"");
            });
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Code).IsRequired().HasMaxLength(64);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(256);
            entity.Property(e => e.Description).HasMaxLength(2048);
            entity.Property(e => e.CurrencyCode).IsRequired().HasMaxLength(16);
            entity.Property(e => e.FunderFullName).IsRequired().HasMaxLength(256);
            entity.HasIndex(e => e.Code).IsUnique();
            entity.HasIndex(e => e.Status);
        });

        modelBuilder.Entity<CampaignStatusHistoryEntity>(entity =>
        {
            entity.ToTable("CampaignStatusHistories");
            entity.HasKey(e => e.Id);
            // "What was its status at time T" reads the latest row at or before T.
            entity.HasIndex(e => new { e.CampaignId, e.ChangedAt });
            entity.HasOne(e => e.Campaign)
                .WithMany(c => c.StatusHistories)
                .HasForeignKey(e => e.CampaignId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CampaignRuleEntity>(entity =>
        {
            entity.ToTable("CampaignRules", t =>
                t.HasCheckConstraint("CK_CampaignRules_Priority_Positive", "\"Priority\" > 0"));
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(256);
            // "The first rule by priority wins" needs priorities to be distinct within a campaign.
            entity.HasIndex(e => new { e.CampaignId, e.Priority }).IsUnique();
            entity.HasOne(e => e.Campaign)
                .WithMany(c => c.Rules)
                .HasForeignKey(e => e.CampaignId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CampaignRuleConditionEntity>(entity =>
        {
            entity.ToTable("CampaignRuleConditions");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Value).IsRequired().HasMaxLength(2048);
            entity.HasOne(e => e.Rule)
                .WithMany(r => r.Conditions)
                .HasForeignKey(e => e.RuleId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CampaignRewardEventEntity>(entity =>
        {
            entity.ToTable("CampaignRewardEvents", t =>
                t.HasCheckConstraint("CK_CampaignRewardEvents_Points_WholePositive", "\"Points\" > 0 AND \"Points\" = trunc(\"Points\")"));
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(256);
            entity.Property(e => e.Points).HasPrecision(18, 2);
            entity.HasOne(e => e.Rule)
                .WithMany(r => r.RewardEvents)
                .HasForeignKey(e => e.RuleId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CampaignTriggerEventEntity>(entity =>
        {
            entity.ToTable("CampaignTriggerEvents");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ConsumerEmail).IsRequired().HasMaxLength(256);
            entity.Property(e => e.ConsumerFullName).IsRequired().HasMaxLength(256);
            entity.Property(e => e.Facts).HasColumnType("jsonb");
            // Recording the same registration (or later, the same purchase) twice is harmless.
            entity.HasIndex(e => new { e.TriggerType, e.SourceId }).IsUnique();
            // The engine's queue: pending events, oldest first.
            entity.HasIndex(e => new { e.Status, e.OccurredAt });
        });

        modelBuilder.Entity<CampaignTriggerCursorEntity>(entity =>
        {
            entity.ToTable("CampaignTriggerCursors");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.TriggerType).IsUnique();
        });

        modelBuilder.Entity<RewardRedemptionEntity>(entity =>
        {
            entity.ToTable("RewardRedemptions", t =>
                // Granted exactly when its Reward transaction is set.
                t.HasCheckConstraint("CK_RewardRedemptions_Granted_HasTransaction",
                    "(\"Status\" = 'Granted') = (\"TransactionId\" IS NOT NULL)"));
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ConsumerEmail).IsRequired().HasMaxLength(256);
            entity.Property(e => e.ConsumerFullName).IsRequired().HasMaxLength(256);
            entity.Property(e => e.OncePerConsumerEmail).HasMaxLength(256);
            entity.Property(e => e.DeclineReason).HasMaxLength(512);
            entity.Property(e => e.Points).HasPrecision(18, 2);
            // One redemption per reward event per triggering event.
            entity.HasIndex(e => new { e.RewardEventId, e.TriggerEventId }).IsUnique();
            // Once per consumer, by account and by email -- NULL for repeatable reward events.
            entity.HasIndex(e => new { e.RewardEventId, e.OncePerConsumerId }).IsUnique();
            entity.HasIndex(e => new { e.RewardEventId, e.OncePerConsumerEmail }).IsUnique();
            // The payout queue, and a campaign's redemptions page.
            entity.HasIndex(e => new { e.CampaignId, e.Status });
            entity.HasIndex(e => e.ConsumerId);
            entity.HasOne(e => e.Campaign)
                .WithMany()
                .HasForeignKey(e => e.CampaignId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.Rule)
                .WithMany()
                .HasForeignKey(e => e.RuleId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.RewardEvent)
                .WithMany()
                .HasForeignKey(e => e.RewardEventId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.TriggerEvent)
                .WithMany()
                .HasForeignKey(e => e.TriggerEventId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.Transaction)
                .WithMany()
                .HasForeignKey(e => e.TransactionId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.AddChangedTracking();

        modelBuilder.ApplyEnumToStringConversions();

        modelBuilder.ApplySoftDeleteFilter();

         base.OnModelCreating(modelBuilder);
    }

    public async Task CreateChangedTrackingAsync<TEntity>(
        EntityState changeType,
        Expression<Func<TEntity, bool>> condition,
        Guid? changedBy = null,
        CancellationToken cancellationToken = default) where TEntity : class, IEntityIdentifier
    {
        await this.CreateChangedTrackingAsync<CmsDbContext, TEntity>(changeType, condition, changedBy, cancellationToken);
    }

    public async Task CreateChangedTrackingAsync<TEntity>(
        EntityEntry<TEntity> entry, 
        Guid? changedBy = null,
        CancellationToken cancellationToken = default) where TEntity : class, IEntityIdentifier
    {
        await this.CreateChangedTrackingAsync<CmsDbContext, TEntity>(entry, changedBy, cancellationToken);
    }
}
