namespace CmsBlazor.BackOffice.WebUI.Models;

// Mirrors CmsBlazor.BusinessCommands.BackOffice.Budgets.Models.Responses.DTOs -- a back-office
// account's budget: money in the real currencies its owner has added, a balance per currency.
public sealed class BudgetDto
{
    public Guid OwnerId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public List<BudgetBalanceDto> Balances { get; set; } = [];
}

public sealed class BudgetBalanceDto
{
    public string CurrencyCode { get; set; } = string.Empty;
    public string CurrencyName { get; set; } = string.Empty;
    public string CurrencySymbol { get; set; } = string.Empty;
    // False once an admin deactivates the currency: still held, but no deposits in it.
    public bool CurrencyIsActive { get; set; }
    public decimal Balance { get; set; }
    // Held for the owner's own pending transactions -- part of Balance, but already promised.
    public decimal Reserved { get; set; }
    // Balance - Reserved: what they can spend right now.
    public decimal Available { get; set; }
    // Empty, nothing held, no open deposit into it -- the owner may remove it.
    public bool CanRemove { get; set; }
}

public sealed class BudgetHistoryDto
{
    public Guid TransactionId { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    // "Incoming" or "Outgoing".
    public string TransactionType { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal BalanceAfter { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTime ChangedDate { get; set; }
}

// The owner's deposit into their own budget.
public sealed class CreateBudgetDepositRequestDto
{
    public string CurrencyCode { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public Guid PaymentMethodId { get; set; }
}
