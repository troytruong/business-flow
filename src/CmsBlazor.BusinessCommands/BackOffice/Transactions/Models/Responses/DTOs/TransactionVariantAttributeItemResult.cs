namespace CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses.DTOs;

// One attribute value of the variant a transaction sold, as it was at that moment.
public sealed class TransactionVariantAttributeItemResult
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}
