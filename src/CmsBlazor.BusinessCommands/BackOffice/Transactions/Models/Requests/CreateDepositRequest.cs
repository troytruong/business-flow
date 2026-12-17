using System.ComponentModel.DataAnnotations;
using CmsBlazor.Core.Attributes.Validations;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Requests;

// An admin's CREDIT SALE to a consumer: Points of a Credit product variant, paid out of the calling
// admin's own budget IN THE CHOSEN CURRENCY, at the variant's price in that currency -- any consumer,
// with no payment method of theirs involved.
//
// A back-office account's budget is never deposited into here: only its owner deposits into it (see
// POST /api/budgets/v1/mine/deposits), so a BackOfficeUser recipient is refused.
public class CreateDepositRequest
{
    // Always Consumer.
    [AllowedValues(PartyType.Consumer, ErrorMessage = "Only a budget's owner deposits into it -- use your own budget's deposit instead.")]
    public PartyType ToPartyType { get; set; } = PartyType.Consumer;

    public Guid ToPartyId { get; set; }

    // Which variant of the Credit product is sold; null sells its default.
    public Guid? VariantId { get; set; }

    // Which of the admin's budget currencies pays (AUD, USD...): the variant must be priced in it.
    // Nothing converts between currencies.
    [RequiredText(ErrorMessage = "Choose which currency of your budget pays for the sale.")]
    public string CurrencyCode { get; set; } = string.Empty;

    // How many points (a whole number; one point = one credit).
    [PositiveWholeNumber("Points must be a whole number greater than zero.")]
    public decimal Points { get; set; }
}
