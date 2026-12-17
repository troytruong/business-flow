using CmsBlazor.BusinessCommands.BackOffice.Budgets.Models.Responses.DTOs;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.BackOffice.Budgets.QueryExtensions;

public static class BudgetQueryExtensions
{
    // The owner's deposits into their own budget that are still open (Pending or Processing). A
    // currency with one can't be removed: the deposit still has to land somewhere.
    public static IQueryable<TransactionEntity> OpenDepositsInto(this IQueryable<TransactionEntity> transactions, Guid ownerId)
        => transactions.Where(t => t.TransactionType == TransactionType.Deposit
            && (t.Status == TransactionStatus.Pending || t.Status == TransactionStatus.Processing)
            && t.TransactionParty.ToPartyId == ownerId
            && t.TransactionParty.ToPartyType == PartyType.BackOfficeUser);

    // The owner's balances (one row per currency their budget holds). Removed currencies are hidden by
    // the soft-delete filter; their history isn't -- see GetBudgetHistoryQueryHandler.
    public static IQueryable<BudgetEntity> OwnedBy(this IQueryable<BudgetEntity> budgets, Guid ownerId)
        => budgets.Where(b => b.OwnerId == ownerId && b.OwnerType == PartyType.BackOfficeUser);

    // Each balance as the API returns it, with its currency's name, symbol and state, and whether the
    // owner may remove it: nothing in it, nothing held, and no open deposit into it (`openDeposits` --
    // OpenDepositsInto the same owner).
    public static IQueryable<BudgetBalanceItemResult> ToBalanceItemResultQueryable(
        this IQueryable<BudgetEntity> budgets,
        IQueryable<CurrencyEntity> currencies,
        IQueryable<TransactionEntity> openDeposits)
        => budgets.Select(b => new BudgetBalanceItemResult
        {
            CurrencyCode = b.CurrencyCode,
            CurrencyName = currencies.Where(c => c.Code == b.CurrencyCode).Select(c => c.Name).FirstOrDefault() ?? b.CurrencyCode,
            CurrencySymbol = currencies.Where(c => c.Code == b.CurrencyCode).Select(c => c.Symbol).FirstOrDefault() ?? string.Empty,
            CurrencyIsActive = currencies.Any(c => c.Code == b.CurrencyCode && c.IsActive),
            Balance = b.Balance,
            Reserved = b.Reserved,
            Available = b.Balance - b.Reserved,
            CanRemove = b.Balance == 0m && b.Reserved == 0m && !openDeposits.Any(t => t.CurrencyCode == b.CurrencyCode)
        });
}
