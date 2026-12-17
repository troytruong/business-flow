using CmsBlazor.Core.Abstracts;

namespace CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses.DTOs;

public sealed class PaymentMethodItemResult : BaseItemResult<PaymentMethodItemResult>
{
    public Guid OwnerId { get; set; }
    // "Consumer" or "BackOfficeUser".
    public string OwnerType { get; set; } = string.Empty;
    public string PaymentType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
}
