using System.ComponentModel.DataAnnotations;
using CmsBlazor.Core.Attributes.Validations;
namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Requests;

public sealed class StoreEstimationSupportItemPriceRequest : IValidatableObject
{
    public Guid LiveNDISSupportItemPriceId { get; set; }
    public decimal Quantity { get; set; }

    // Optional consumer-entered price, overriding the catalogue's current PriceLimit for this
    // line's snapshot -- lets a consumer adjust an estimate to their own quote/assumption instead
    // of always taking the live catalogue price. Null keeps the existing behavior (use the
    // catalogue price as-is).
    [NotNegative("Price cannot be negative for any selected support item price.")]
    public decimal? PriceLimit { get; set; }

    // Whole units, 1 to 99, on every line.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var error = Quantity <= 0 ? "Quantity must be greater than zero for every selected support item price."
            : Quantity != decimal.Truncate(Quantity) ? "Quantity must be a whole number for every selected support item price."
            : Quantity > 99 ? "Quantity cannot exceed 99 for any selected support item price."
            : null;
        if (error != null)
        {
            yield return new ValidationResult(error, [nameof(Quantity)]);
        }
    }
}
