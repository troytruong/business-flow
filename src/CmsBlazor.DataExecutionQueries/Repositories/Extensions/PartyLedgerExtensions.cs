using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.DataExecutionQueries.Repositories.Extensions;

// One balance a transaction can move: a consumer's CREDITS (their CreditEntity row), or ONE CURRENCY
// of a back-office account's BUDGET (the BudgetEntity row for that owner and currency -- a budget
// holds money in real currencies only, a separate balance per currency).
public readonly record struct LedgerAccount(PartyType PartyType, Guid PartyId, string CurrencyCode)
{
    public static LedgerAccount Credits(Guid consumerId) => new(PartyType.Consumer, consumerId, null);

    public static LedgerAccount Budget(Guid ownerId, string currencyCode) => new(PartyType.BackOfficeUser, ownerId, currencyCode);

    public bool IsBudget => PartyType == PartyType.BackOfficeUser;
}

// Every change to a balance goes through here -- a budget's on IBudgetRepository, a consumer's
// credits on ICreditRepository, each writing its ledger rows through the matching history
// repository. Shared by the BackOffice (credit sales, budget deposits, campaign rewards) and the
// PublicSite (a consumer buying an estimation), hence generic over the identity type. Both tables
// are owned by (OwnerId, OwnerType) -- plus CurrencyCode for a budget -- and every lookup matches all
// of them, which is the unique index.
//
// Both tables live in cms_blazor with the transactions, so call these INSIDE
// ICmsUnitOfWork.ExecuteInTransactionAsync, with the repositories of the unit of work that lambda
// receives, and a whole deposit, completion, cancellation or purchase commits or rolls back as one.
// Nothing here saves: the caller does.
//
// Balance and Reserved are never read, changed in memory and saved back -- two concurrent requests
// would both read the same value and the last save would win. Every change is instead one
// conditional ExecuteUpdate that checks and changes the row in a single statement; zero rows
// affected means the check failed. Two consequences to keep in mind:
// - ExecuteUpdate bypasses the change tracker, so BaseUnitOfWork's audit stamping never sees it;
//   ModifiedDate/ModifiedBy are set here by hand.
// - Never also load one of these rows tracked and save it in the same request: the tracked copy is
//   stale after an ExecuteUpdate, and saving it would overwrite the atomic result.
//
// Reserved is what's promised to the owner's own Pending/Processing transactions. Available is
// Balance - Reserved. Holds write no ledger rows -- only value actually moving in or out does, and
// every ledger row names the transaction that moved it (there are no manual adjustments).
public static class PartyLedgerExtensions
{
    // ── Budgets ─────────────────────────────────────────────────────────────

    // Holds `amount` for a transaction this budget pays. False when what's available doesn't cover
    // it -- including when the balance row doesn't exist yet, which is simply zero available, so a
    // payer's row is never created here.
    public static async Task<bool> TryHoldAsync<TUserIdentity>(
        this IBudgetRepository<TUserIdentity> budgets,
        LedgerAccount account,
        decimal amount,
        Guid actingUserId,
        CancellationToken cancellationToken)
        where TUserIdentity : IdentityUser<Guid>
    {
        var now = DateTime.UtcNow;
        return await budgets.Of(account)
            .Where(b => b.Balance - b.Reserved >= amount)
            .ExecuteUpdateAsync(s => s
                .SetProperty(b => b.Reserved, b => b.Reserved + amount)
                .SetProperty(b => b.ModifiedDate, now)
                .SetProperty(b => b.ModifiedBy, actingUserId), cancellationToken) > 0;
    }

    // Gives a hold back. False when less than `amount` is held, which means Reserved has drifted
    // from the owner's open transactions.
    public static async Task<bool> TryReleaseAsync<TUserIdentity>(
        this IBudgetRepository<TUserIdentity> budgets,
        LedgerAccount account,
        decimal amount,
        Guid actingUserId,
        CancellationToken cancellationToken)
        where TUserIdentity : IdentityUser<Guid>
    {
        var now = DateTime.UtcNow;
        return await budgets.Of(account)
            .Where(b => b.Reserved >= amount)
            .ExecuteUpdateAsync(s => s
                .SetProperty(b => b.Reserved, b => b.Reserved - amount)
                .SetProperty(b => b.ModifiedDate, now)
                .SetProperty(b => b.ModifiedBy, actingUserId), cancellationToken) > 0;
    }

    // Pays out a hold: `amount` leaves Balance and Reserved together, and an Outgoing row is written.
    // False under the same drift condition as TryReleaseAsync -- the caller must roll back rather
    // than pay out what was never held.
    public static async Task<bool> TrySettleHoldAsync<TUserIdentity>(
        this IBudgetRepository<TUserIdentity> budgets,
        IBudgetHistoryRepository<TUserIdentity> histories,
        LedgerAccount account,
        decimal amount,
        Guid transactionId,
        string reason,
        Guid actingUserId,
        CancellationToken cancellationToken)
        where TUserIdentity : IdentityUser<Guid>
    {
        var now = DateTime.UtcNow;
        var settled = await budgets.Of(account)
            .Where(b => b.Reserved >= amount && b.Balance >= amount)
            .ExecuteUpdateAsync(s => s
                .SetProperty(b => b.Balance, b => b.Balance - amount)
                .SetProperty(b => b.Reserved, b => b.Reserved - amount)
                .SetProperty(b => b.ModifiedDate, now)
                .SetProperty(b => b.ModifiedBy, actingUserId), cancellationToken);
        if (settled == 0)
        {
            return false;
        }

        await budgets.AppendHistoryAsync(histories, account, incoming: false, amount, transactionId, reason, cancellationToken);
        return true;
    }

    // A direct deduction with no hold behind it -- a campaign reward, paid by that transaction. Only
    // spends what is AVAILABLE: what's held for a pending transaction isn't free to take back, or
    // completing that transaction would later overdraw the balance.
    public static async Task<bool> TryDebitAsync<TUserIdentity>(
        this IBudgetRepository<TUserIdentity> budgets,
        IBudgetHistoryRepository<TUserIdentity> histories,
        LedgerAccount account,
        decimal amount,
        Guid transactionId,
        string reason,
        Guid actingUserId,
        CancellationToken cancellationToken)
        where TUserIdentity : IdentityUser<Guid>
    {
        var now = DateTime.UtcNow;
        var debited = await budgets.Of(account)
            .Where(b => b.Balance - b.Reserved >= amount)
            .ExecuteUpdateAsync(s => s
                .SetProperty(b => b.Balance, b => b.Balance - amount)
                .SetProperty(b => b.ModifiedDate, now)
                .SetProperty(b => b.ModifiedBy, actingUserId), cancellationToken);
        if (debited == 0)
        {
            return false;
        }

        await budgets.AppendHistoryAsync(histories, account, incoming: false, amount, transactionId, reason, cancellationToken);
        return true;
    }

    // Pays `amount` in, with an Incoming row. Get-or-create: the currency's first ever incoming opens
    // its balance row, inserted with its final balance when the caller saves. If two first incomings
    // race, the unique index fails one of them, its whole transaction rolls back with nothing moved,
    // and a retry finds the row. Money arriving in a currency the owner has since REMOVED from their
    // budget (a deposit racing the removal) puts that currency back -- a removed row is always
    // empty, so it simply reopens.
    public static async Task CreditAsync<TUserIdentity>(
        this IBudgetRepository<TUserIdentity> budgets,
        IBudgetHistoryRepository<TUserIdentity> histories,
        LedgerAccount account,
        decimal amount,
        Guid transactionId,
        string reason,
        Guid actingUserId,
        CancellationToken cancellationToken)
        where TUserIdentity : IdentityUser<Guid>
    {
        var now = DateTime.UtcNow;
        var credited = await budgets.Of(account)
            .ExecuteUpdateAsync(s => s
                .SetProperty(b => b.Balance, b => b.Balance + amount)
                .SetProperty(b => b.IsDeleted, false)
                .SetProperty(b => b.DeletedAt, (DateTime?)null)
                .SetProperty(b => b.DeletedBy, (Guid?)null)
                .SetProperty(b => b.ModifiedDate, now)
                .SetProperty(b => b.ModifiedBy, actingUserId), cancellationToken);
        if (credited > 0)
        {
            await budgets.AppendHistoryAsync(histories, account, incoming: true, amount, transactionId, reason, cancellationToken);
            return;
        }

        // A new row holds exactly `amount`, so that IS its balance after -- nothing to re-read.
        var budget = new BudgetEntity
        {
            OwnerId = account.PartyId,
            OwnerType = account.PartyType,
            CurrencyCode = account.CurrencyCode,
            Balance = amount
        };
        await budgets.AddAsync(budget);
        await histories.AddAsync(new BudgetHistoryEntity
        {
            BudgetId = budget.Id,
            TransactionId = transactionId,
            TransactionType = BudgetTransactionType.Incoming,
            Amount = amount,
            BalanceAfter = amount,
            Reason = reason
        });
    }

    // ── Consumer credits ────────────────────────────────────────────────────

    // Holds `amount` for a transaction these credits pay; false when what's available doesn't cover it.
    public static async Task<bool> TryHoldAsync<TUserIdentity>(
        this ICreditRepository<TUserIdentity> credits,
        LedgerAccount account,
        decimal amount,
        Guid actingUserId,
        CancellationToken cancellationToken)
        where TUserIdentity : IdentityUser<Guid>
    {
        var now = DateTime.UtcNow;
        return await credits.Of(account)
            .Where(c => c.Balance - c.Reserved >= amount)
            .ExecuteUpdateAsync(s => s
                .SetProperty(c => c.Reserved, c => c.Reserved + amount)
                .SetProperty(c => c.ModifiedDate, now)
                .SetProperty(c => c.ModifiedBy, actingUserId), cancellationToken) > 0;
    }

    // Gives a hold back; false when less than `amount` is held.
    public static async Task<bool> TryReleaseAsync<TUserIdentity>(
        this ICreditRepository<TUserIdentity> credits,
        LedgerAccount account,
        decimal amount,
        Guid actingUserId,
        CancellationToken cancellationToken)
        where TUserIdentity : IdentityUser<Guid>
    {
        var now = DateTime.UtcNow;
        return await credits.Of(account)
            .Where(c => c.Reserved >= amount)
            .ExecuteUpdateAsync(s => s
                .SetProperty(c => c.Reserved, c => c.Reserved - amount)
                .SetProperty(c => c.ModifiedDate, now)
                .SetProperty(c => c.ModifiedBy, actingUserId), cancellationToken) > 0;
    }

    // Pays out a hold, with an Outgoing row; false when less than `amount` is held.
    public static async Task<bool> TrySettleHoldAsync<TUserIdentity>(
        this ICreditRepository<TUserIdentity> credits,
        ICreditHistoryRepository<TUserIdentity> histories,
        LedgerAccount account,
        decimal amount,
        Guid transactionId,
        string reason,
        Guid actingUserId,
        CancellationToken cancellationToken)
        where TUserIdentity : IdentityUser<Guid>
    {
        var now = DateTime.UtcNow;
        var settled = await credits.Of(account)
            .Where(c => c.Reserved >= amount && c.Balance >= amount)
            .ExecuteUpdateAsync(s => s
                .SetProperty(c => c.Balance, c => c.Balance - amount)
                .SetProperty(c => c.Reserved, c => c.Reserved - amount)
                .SetProperty(c => c.ModifiedDate, now)
                .SetProperty(c => c.ModifiedBy, actingUserId), cancellationToken);
        if (settled == 0)
        {
            return false;
        }

        await credits.AppendHistoryAsync(histories, account, incoming: false, amount, transactionId, reason, cancellationToken);
        return true;
    }

    // A direct deduction with no hold behind it -- a consumer's estimation purchase. Only spends what
    // is AVAILABLE.
    public static async Task<bool> TryDebitAsync<TUserIdentity>(
        this ICreditRepository<TUserIdentity> credits,
        ICreditHistoryRepository<TUserIdentity> histories,
        LedgerAccount account,
        decimal amount,
        Guid transactionId,
        string reason,
        Guid actingUserId,
        CancellationToken cancellationToken)
        where TUserIdentity : IdentityUser<Guid>
    {
        var now = DateTime.UtcNow;
        var debited = await credits.Of(account)
            .Where(c => c.Balance - c.Reserved >= amount)
            .ExecuteUpdateAsync(s => s
                .SetProperty(c => c.Balance, c => c.Balance - amount)
                .SetProperty(c => c.ModifiedDate, now)
                .SetProperty(c => c.ModifiedBy, actingUserId), cancellationToken);
        if (debited == 0)
        {
            return false;
        }

        await credits.AppendHistoryAsync(histories, account, incoming: false, amount, transactionId, reason, cancellationToken);
        return true;
    }

    // Pays `amount` in, with an Incoming row. Get-or-create: a consumer's first ever incoming opens
    // their balance row, inserted with its final balance when the caller saves (a race fails one
    // transaction on the unique index, as for a budget).
    public static async Task CreditAsync<TUserIdentity>(
        this ICreditRepository<TUserIdentity> credits,
        ICreditHistoryRepository<TUserIdentity> histories,
        LedgerAccount account,
        decimal amount,
        Guid transactionId,
        string reason,
        Guid actingUserId,
        CancellationToken cancellationToken)
        where TUserIdentity : IdentityUser<Guid>
    {
        var now = DateTime.UtcNow;
        var credited = await credits.Of(account)
            .ExecuteUpdateAsync(s => s
                .SetProperty(c => c.Balance, c => c.Balance + amount)
                .SetProperty(c => c.ModifiedDate, now)
                .SetProperty(c => c.ModifiedBy, actingUserId), cancellationToken);
        if (credited > 0)
        {
            await credits.AppendHistoryAsync(histories, account, incoming: true, amount, transactionId, reason, cancellationToken);
            return;
        }

        // A new row holds exactly `amount`, so that IS its balance after -- nothing to re-read.
        var credit = new CreditEntity { OwnerId = account.PartyId, OwnerType = account.PartyType, Balance = amount };
        await credits.AddAsync(credit);
        await histories.AddAsync(new CreditHistoryEntity
        {
            CreditId = credit.Id,
            TransactionId = transactionId,
            TransactionType = CreditTransactionType.Incoming,
            Amount = amount,
            BalanceAfter = amount,
            Reason = reason
        });
    }

    // ── Shared ──────────────────────────────────────────────────────────────

    // The owner's row for that currency, REMOVED or not (the soft-delete filter is ignored): a removed
    // row is empty, so nothing can be held on, settled from or debited from it, and CreditAsync
    // reopens it rather than colliding with it on the unique index.
    private static IQueryable<BudgetEntity> Of<TUserIdentity>(this IBudgetRepository<TUserIdentity> budgets, LedgerAccount account)
        where TUserIdentity : IdentityUser<Guid>
    {
        if (!account.IsBudget)
        {
            throw new ArgumentException("A budget function was given a consumer's credits account.", nameof(account));
        }

        return budgets.Query
            .IgnoreQueryFilters()
            .Where(b => b.OwnerId == account.PartyId && b.OwnerType == account.PartyType && b.CurrencyCode == account.CurrencyCode);
    }

    private static IQueryable<CreditEntity> Of<TUserIdentity>(this ICreditRepository<TUserIdentity> credits, LedgerAccount account)
        where TUserIdentity : IdentityUser<Guid>
    {
        if (account.IsBudget)
        {
            throw new ArgumentException("A credits function was given a budget account.", nameof(account));
        }

        return credits.Query.Where(c => c.OwnerId == account.PartyId && c.OwnerType == account.PartyType);
    }

    // BalanceAfter is re-read, never computed from an earlier read: this is the balance the update just
    // produced, and the row stays locked by this transaction until it commits.
    private static async Task AppendHistoryAsync<TUserIdentity>(
        this IBudgetRepository<TUserIdentity> budgets,
        IBudgetHistoryRepository<TUserIdentity> histories,
        LedgerAccount account,
        bool incoming,
        decimal amount,
        Guid transactionId,
        string reason,
        CancellationToken cancellationToken)
        where TUserIdentity : IdentityUser<Guid>
    {
        var budget = await budgets.Of(account)
            .AsNoTracking()
            .Select(b => new { b.Id, b.Balance })
            .FirstAsync(cancellationToken);

        await histories.AddAsync(new BudgetHistoryEntity
        {
            BudgetId = budget.Id,
            TransactionId = transactionId,
            TransactionType = incoming ? BudgetTransactionType.Incoming : BudgetTransactionType.Outgoing,
            Amount = amount,
            BalanceAfter = budget.Balance,
            Reason = reason
        });
    }

    private static async Task AppendHistoryAsync<TUserIdentity>(
        this ICreditRepository<TUserIdentity> credits,
        ICreditHistoryRepository<TUserIdentity> histories,
        LedgerAccount account,
        bool incoming,
        decimal amount,
        Guid transactionId,
        string reason,
        CancellationToken cancellationToken)
        where TUserIdentity : IdentityUser<Guid>
    {
        var credit = await credits.Of(account)
            .AsNoTracking()
            .Select(c => new { c.Id, c.Balance })
            .FirstAsync(cancellationToken);

        await histories.AddAsync(new CreditHistoryEntity
        {
            CreditId = credit.Id,
            TransactionId = transactionId,
            TransactionType = incoming ? CreditTransactionType.Incoming : CreditTransactionType.Outgoing,
            Amount = amount,
            BalanceAfter = credit.Balance,
            Reason = reason
        });
    }
}
