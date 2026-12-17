using CmsBlazor.Core.Attributes.Validations;
namespace CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Requests;

// A consumer buys credits: Points of a Credit product variant, paid with one of their own payment
// methods. There is no payment gateway -- the purchase stays Pending until an admin confirms the
// money arrived and completes it.
public class PurchaseCreditsRequest
{
    public Guid PaymentMethodId { get; set; }

    // Null buys the Credit product's default variant.
    public Guid? VariantId { get; set; }

    // The currency the consumer pays in (AUD, USD...): the variant must be priced in it.
    [RequiredText(ErrorMessage = "Choose the currency you pay in.")]
    public string CurrencyCode { get; set; } = string.Empty;

    // A whole number; one point = one credit.
    [PositiveWholeNumber("Points must be a whole number greater than zero.")]
    public decimal Points { get; set; }
}
