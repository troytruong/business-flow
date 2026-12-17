using CmsBlazor.Core.Abstracts;

namespace CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses.DTOs;

// Flattens TransactionEntity together with its one TransactionPartyEntity and one
// TransactionPaymentEntity -- callers always want all three together, and each of those is a
// strict one-per-transaction row, so nesting them would add a level for nothing.
//
// Party fields are named *Party, not *Consumer: either side may be a back-office admin, and calling
// an admin id "FromConsumerId" is exactly the mislabelling this shape exists to avoid.
public sealed class TransactionItemResult : BaseItemResult<TransactionItemResult>
{
    public decimal Quantity { get; set; }
    public decimal Amount { get; set; }
    public string Status { get; set; } = string.Empty;
    public string TransactionType { get; set; } = string.Empty;
    public Guid? ReferenceEntityId { get; set; }
    public string ReferenceEntityType { get; set; } = string.Empty;

    // All null when the value came from OUTSIDE the system -- an owner's budget deposit, a consumer
    // buying credits with their own money.
    public Guid? FromPartyId { get; set; }
    public string FromPartyType { get; set; }
    public string FromPartyFullName { get; set; }

    // All null when the transaction has no recipient -- a purchase, whose credits are consumed.
    public Guid? ToPartyId { get; set; }
    public string ToPartyType { get; set; }
    public string ToPartyFullName { get; set; }

    // How it was paid: the method's type, or "Budget" when an admin paid from their own budget (a
    // credit sale in the BackOffice) -- then there is no PaymentMethodId.
    public string PaymentType { get; set; }
    public Guid? PaymentMethodId { get; set; }
    public string PaymentStatus { get; set; }
    public Guid? PayerId { get; set; }
    public string PayerType { get; set; }

    // What the transaction is in: the internal currency (credits) for an estimation purchase or a
    // top-up, a real one (AUD) for a credit sale. The ledgers move Amount for the first, Quantity
    // (points, one credit each) for the second.
    public string CurrencyCode { get; set; }

    // A snapshot of what was sold, copied from the catalogue at that moment -- all null for a top-up,
    // which sells nothing. Copies, not links: they read the same whatever later happens to the
    // catalogue.
    public string ProductCode { get; set; }
    public string ProductName { get; set; }
    public string ProductTypeCode { get; set; }
    public string ProductTypeName { get; set; }
    public string VariantCode { get; set; }
    public string VariantName { get; set; }
    public IReadOnlyList<TransactionVariantAttributeItemResult> VariantAttributes { get; set; } = [];
    public string UnitTypeCode { get; set; }
    public string UnitTypeName { get; set; }
    public decimal? UnitPrice { get; set; }

    public IReadOnlyList<TransactionHistoryItemResult> Histories { get; set; } = [];
}
