using System.ComponentModel.DataAnnotations;
using CmsBlazor.Core.Attributes.Validations;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Requests;

public class CreatePaymentMethodRequest
{
    // Defaults to Consumer, so an omitted ownerType keeps the consumer-owned case working.
    public PartyType OwnerType { get; set; } = PartyType.Consumer;

    // Only read when OwnerType is Consumer. A BackOfficeUser method always belongs to the CALLING
    // admin, so an admin cannot create one on somebody else's behalf -- see the handler.
    public Guid ConsumerId { get; set; }

    // Budget is how an admin pays from their own budget -- a kind of payment, never a method anyone holds.
    [EnumDataType(typeof(PaymentType), ErrorMessage = "That payment type can't be a payment method.")]
    [DeniedValues(PaymentType.Budget, ErrorMessage = "That payment type can't be a payment method.")]
    public PaymentType PaymentType { get; set; }

    // Display label only -- never a card number or any other secret. See PaymentMethodEntity.
    [RequiredText]
    public string DisplayName { get; set; } = string.Empty;
}
