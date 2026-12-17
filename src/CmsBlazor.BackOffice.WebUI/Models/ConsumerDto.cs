namespace CmsBlazor.BackOffice.WebUI.Models;

// Mirrors ConsumerItemResult.
public sealed class ConsumerDto
{
    public Guid Id { get; set; }
    public string ClientId { get; set; } = string.Empty;
    public DateTime CreatedDate { get; set; }
    public DateTime? ModifiedDate { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public bool IsDeleted { get; set; }
    public bool MustChangePassword { get; set; }

    // "NDISParticipant", "NDISProvider", or "NDISSupportCoordinator".
    public string Role { get; set; } = string.Empty;

    // Only populated by GetConsumerByIdAsync (the detail view) -- always empty on rows from
    // GetConsumersAsync's list, same as the API's own ConsumerItemResult.Consents.
    public List<ConsumerConsentSummaryDto> Consents { get; set; } = [];
}

// Mirrors CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses.DTOs.ConsumerConsentSummaryItemResult.
public sealed class ConsumerConsentSummaryDto
{
    public string ConsentType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime InteractionDate { get; set; }
    public DateTime LastUpdatedDate { get; set; }
}

// Mirrors CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses.DTOs.ConsumerConsentHistoryItemResult.
public sealed class ConsumerConsentHistoryDto
{
    public string ConsentType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime InteractionDate { get; set; }
    public DateTime ChangedDate { get; set; }
}

// Mirrors CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Requests.ResetConsumerPasswordRequest.
public sealed class ResetConsumerPasswordRequestDto
{
    public string NewPassword { get; set; } = string.Empty;
}

// Mirrors CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Requests.SetConsumerRoleRequest.
public sealed class SetConsumerRoleRequestDto
{
    public string Role { get; set; } = string.Empty;
}

// Mirrors CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses.DTOs.ConsumerCreditItemResult.
public sealed class ConsumerCreditDto
{
    public Guid Id { get; set; }
    public Guid ConsumerId { get; set; }
    public decimal Balance { get; set; }
    // Held for this consumer's own pending transactions -- part of Balance, but already promised.
    public decimal Reserved { get; set; }
    // Balance - Reserved: what they can spend right now.
    public decimal Available { get; set; }
}

// Mirrors CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses.DTOs.ConsumerCreditHistoryItemResult.
public sealed class ConsumerCreditHistoryDto
{
    // "Incoming" or "Outgoing".
    public string TransactionType { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal BalanceAfter { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTime ChangedDate { get; set; }
}

// Mirrors CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses.DTOs.PaymentMethodItemResult.
public sealed class PaymentMethodDto
{
    public Guid Id { get; set; }
    public Guid OwnerId { get; set; }
    // "Consumer" or "BackOfficeUser".
    public string OwnerType { get; set; } = string.Empty;
    // "CreditPoint", "CreditCard", "Cash" or "BankTransfer".
    public string PaymentType { get; set; } = string.Empty;
    // "Active" or "Inactive".
    public string Status { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
}

// Mirrors CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses.DTOs.TransactionItemResult.
public sealed class TransactionDto
{
    public Guid Id { get; set; }
    public decimal Quantity { get; set; }
    public decimal Amount { get; set; }
    // "Pending", "Processing" or "Completed".
    public string Status { get; set; } = string.Empty;
    // "Deposit", "Withdraw", "Transfer", "Paid", "Refund", "Return" or "Void".
    public string TransactionType { get; set; } = string.Empty;
    // Either party may be a consumer or a back-office admin -- see TransactionPartyEntity.
    // All null when the value came from outside the system (a consumer's own money, an owner's
    // deposit into their budget).
    public Guid? FromPartyId { get; set; }
    public string? FromPartyType { get; set; }
    public string? FromPartyFullName { get; set; }
    // All null for a purchase: the credits a consumer spends on an estimation are consumed.
    public Guid? ToPartyId { get; set; }
    public string? ToPartyType { get; set; }
    public string? ToPartyFullName { get; set; }
    // How it was paid: "Budget" (an admin's own budget -- no PaymentMethodId), or a method's type.
    public string? PaymentType { get; set; }
    public Guid? PaymentMethodId { get; set; }
    public string? PaymentStatus { get; set; }
    public Guid? PayerId { get; set; }
    public string? PayerType { get; set; }
    // The internal currency (credits) for a purchase or top-up, a real one (AUD) for a credit sale.
    public string? CurrencyCode { get; set; }
    // A snapshot of what was sold; null for a top-up.
    public string? ProductName { get; set; }
    public string? VariantName { get; set; }
    public string? UnitTypeName { get; set; }
    public decimal? UnitPrice { get; set; }
    public DateTime CreatedDate { get; set; }
    public List<TransactionHistoryDto> Histories { get; set; } = [];
}

// Mirrors CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses.DTOs.TransactionHistoryItemResult.
public sealed class TransactionHistoryDto
{
    public string Status { get; set; } = string.Empty;
    public string TransactionType { get; set; } = string.Empty;
    public DateTime ChangedDate { get; set; }
}

// Mirrors CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Requests.CreateDepositRequest,
// in its credit-sale shape: the calling admin sells Points of a Credit variant to a consumer, paid
// from the admin's own budget in the chosen currency.
public sealed class SellCreditsRequestDto
{
    public string ToPartyType { get; set; } = "Consumer";
    public Guid ToPartyId { get; set; }
    public Guid? VariantId { get; set; }
    // The budget currency that pays; the variant must be priced in it.
    public string CurrencyCode { get; set; } = string.Empty;
    // A whole number; one point = one credit.
    public decimal Points { get; set; }
}

// Mirrors CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Requests.UpdateTransactionStatusRequest.
public sealed class UpdateTransactionStatusRequestDto
{
    public string Status { get; set; } = string.Empty;
}
