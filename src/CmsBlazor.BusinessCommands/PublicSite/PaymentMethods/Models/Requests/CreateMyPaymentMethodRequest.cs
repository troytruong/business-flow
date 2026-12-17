using System.ComponentModel.DataAnnotations;
using CmsBlazor.Core.Attributes.Validations;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.Models.Requests;

// Always owned by the calling consumer -- there is no owner field to get wrong.
public class CreateMyPaymentMethodRequest
{
    // Credits can't buy credits, and Budget is an admin paying from their own budget -- neither is a
    // method a consumer holds.
    [EnumDataType(typeof(PaymentType), ErrorMessage = "Choose a card, cash or bank transfer.")]
    [DeniedValues(PaymentType.CreditPoint, PaymentType.Budget, ErrorMessage = "Choose a card, cash or bank transfer.")]
    public PaymentType PaymentType { get; set; }

    // Display label only -- never a card number or any other secret. See PaymentMethodEntity.
    [RequiredText(256)]
    public string DisplayName { get; set; } = string.Empty;
}
