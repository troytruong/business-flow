using System.Text.Json.Serialization;

namespace CmsBlazor.Database.Cms.Enums;

// How a payment settles. CreditPoint is the internal balance (CreditEntity); CreditCard, Cash and
// BankTransfer settle outside this system, so a transaction paid by one of those only ever records
// that it happened -- no gateway integration lives here. Budget is an admin paying from their own
// budget (BudgetEntity): it is only ever a TransactionPaymentEntity.PaymentType, never a
// PaymentMethodEntity -- nobody can create a "Budget" payment method.
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PaymentType
{
    CreditPoint,
    CreditCard,
    Cash,
    BankTransfer,
    Budget
}
