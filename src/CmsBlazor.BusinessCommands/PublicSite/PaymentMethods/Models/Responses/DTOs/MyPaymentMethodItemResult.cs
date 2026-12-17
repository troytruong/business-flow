using CmsBlazor.Core.Abstracts;

namespace CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.Models.Responses.DTOs;

public sealed class MyPaymentMethodItemResult : BaseItemResult<MyPaymentMethodItemResult>
{
    public string PaymentType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
}
