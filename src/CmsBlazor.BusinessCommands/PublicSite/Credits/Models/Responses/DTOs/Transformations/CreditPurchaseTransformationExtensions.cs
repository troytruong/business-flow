using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Responses.DTOs.Transformations;

public static class CreditPurchaseTransformationExtensions
{
    // In-memory, over a transaction materialized with its TransactionPayment: Status is an enum
    // rendered with .ToString(), which EF can't translate on top of its enum-to-string conversion.
    public static CreditPurchaseItemResult ToCreditPurchaseItemResult(this TransactionEntity transaction)
        => new()
        {
            Id = transaction.Id,
            Status = transaction.Status.ToString(),
            Points = transaction.Quantity,
            UnitPrice = transaction.UnitPrice,
            Amount = transaction.Amount,
            CurrencyCode = transaction.CurrencyCode ?? string.Empty,
            ProductName = transaction.ProductName ?? string.Empty,
            VariantCode = transaction.VariantCode ?? string.Empty,
            VariantName = transaction.VariantName ?? string.Empty,
            PaymentMethodId = transaction.TransactionPayment?.PaymentMethodId,
            CreatedDate = transaction.CreatedDate,
            ModifiedDate = transaction.ModifiedDate
        };
}
