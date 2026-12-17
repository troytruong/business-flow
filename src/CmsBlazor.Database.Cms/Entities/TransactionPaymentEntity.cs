using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.Database.Cms.Entities;

// How a TransactionEntity is actually settled -- one row per transaction (unique index on
// TransactionId): how it was paid (PaymentType), the payment method used when there is one, and who
// paid.
//
// Carries its OWN Status, separate from the transaction's: settlement can still be Processing while
// the transaction it belongs to has already moved on, and vice versa. Both use the same
// TransactionStatus enum.
public class TransactionPaymentEntity : BaseEntity
{
    public Guid TransactionId { get; set; }
    public TransactionEntity Transaction { get; set; }

    // How it was paid -- a snapshot of the method's type, or Budget when the payer's own budget paid
    // (an admin's credit sale), which is no payment method at all.
    public PaymentType PaymentType { get; set; }

    // Null exactly when PaymentType is Budget (a CHECK constraint).
    public Guid? PaymentMethodId { get; set; }
    public PaymentMethodEntity PaymentMethod { get; set; }

    public TransactionStatus Status { get; set; }

    // Whose money this is. Always equals the payment method's owner (or, for Budget, the owner of the
    // budget that paid), and normally also equals
    // TransactionPartyEntity.FromPartyId -- kept separately because a third party can settle
    // someone else's transaction. Typed and FK-less for the same cross-database reason as the party
    // ids; no name snapshot here, since the party row already carries the same party's name.
    public Guid PayerId { get; set; }
    public PartyType PayerType { get; set; }
}
