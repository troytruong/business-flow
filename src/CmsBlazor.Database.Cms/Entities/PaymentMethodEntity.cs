using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.Database.Cms.Entities;

// One way a party can pay. The owner is a back-office admin or a consumer (OwnerId qualified by
// OwnerType, no foreign key -- the owner lives in an identity database, this row in cms_blazor).
// Only an admin's own methods ever fund anything (a deposit). A consumer's are kept as theirs but
// fund nothing: a consumer's only spending is credits on their own estimations.
//
// Soft-deletable rather than hard-deletable because TransactionPaymentEntity rows keep pointing at
// it forever -- a completed payment must stay readable ("paid by credit card") long after the owner
// removes that card.
public class PaymentMethodEntity : BaseEntity, ISoftDeletable
{
    public Guid OwnerId { get; set; }
    public PartyType OwnerType { get; set; }

    public PaymentType PaymentType { get; set; }

    public PaymentMethodStatus Status { get; set; }

    // Free-text label the owner sees ("Visa ending 4242"). Never holds a real card number or any
    // other secret -- nothing in this system takes custody of payment credentials.
    public string DisplayName { get; set; } = string.Empty;

    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }

    public ICollection<TransactionPaymentEntity> TransactionPayments { get; set; } = new List<TransactionPaymentEntity>();
}
