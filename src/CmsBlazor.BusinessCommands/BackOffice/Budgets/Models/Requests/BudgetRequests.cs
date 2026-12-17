using System.ComponentModel.DataAnnotations;
using CmsBlazor.Core.Attributes.Validations;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.BackOffice.Budgets.Models.Requests;

// The owner deposits money into their OWN budget -- nobody else can. Paid from outside the system
// with one of the owner's own payment methods, in a currency their budget holds (never credits); it
// lands in the budget's balance in that currency once an admin completes the deposit.
public class CreateBudgetDepositRequest
{
    public string CurrencyCode { get; set; } = string.Empty;

    [Positive("Amount must be greater than zero.")]
    public decimal Amount { get; set; }

    public Guid PaymentMethodId { get; set; }
}

// The owner adds a currency to their OWN budget -- any active real currency, never credits.
public class AddBudgetCurrencyRequest
{
    [RequiredText(ErrorMessage = "Choose a currency to add.")]
    public string CurrencyCode { get; set; } = string.Empty;
}

// One of the caller's own payment methods -- what they pay their budget deposits with.
public class CreateBudgetPaymentMethodRequest
{
    // Budget is how an admin pays from their own budget -- a kind of payment, never a method anyone holds.
    [EnumDataType(typeof(PaymentType), ErrorMessage = "That payment type can't be a payment method.")]
    [DeniedValues(PaymentType.Budget, ErrorMessage = "That payment type can't be a payment method.")]
    public PaymentType PaymentType { get; set; }

    // Display label only -- never a card number or any other secret. See PaymentMethodEntity.
    [RequiredText]
    public string DisplayName { get; set; } = string.Empty;
}
