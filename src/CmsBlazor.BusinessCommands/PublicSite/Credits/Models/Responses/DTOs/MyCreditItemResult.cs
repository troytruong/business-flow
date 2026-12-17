namespace CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Responses.DTOs;

// The calling consumer's credits. All zero for a consumer who has never been credited.
public sealed class MyCreditItemResult
{
    public decimal Balance { get; set; }

    // Held for this consumer's own pending transactions -- part of Balance, but already promised.
    public decimal Reserved { get; set; }

    // Balance - Reserved: what they can spend on an estimation right now.
    public decimal Available { get; set; }
}
