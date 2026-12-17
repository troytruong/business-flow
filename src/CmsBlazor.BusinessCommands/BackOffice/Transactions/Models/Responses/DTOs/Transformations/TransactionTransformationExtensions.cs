using System.Text.Json;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses.DTOs.Transformations;

public static class TransactionTransformationExtensions
{
    private static readonly JsonSerializerOptions VariantAttributesJson = new() { PropertyNameCaseInsensitive = true };

    // In-memory mapping over an already-materialized entity: every field here is an enum rendered
    // with .ToString(), which EF cannot translate on top of its own enum-to-string column
    // conversion. Callers therefore Include + ToListAsync first, then map through this.
    public static TransactionItemResult ToItemResult(this TransactionEntity transaction)
    {
        return new TransactionItemResult
        {
            Id = transaction.Id,
            Quantity = transaction.Quantity,
            Amount = transaction.Amount,
            Status = transaction.Status.ToString(),
            TransactionType = transaction.TransactionType.ToString(),
            ReferenceEntityId = transaction.ReferenceEntityId,
            ReferenceEntityType = transaction.ReferenceEntityType.ToString(),
            CurrencyCode = transaction.CurrencyCode,
            ProductCode = transaction.ProductCode,
            ProductName = transaction.ProductName,
            ProductTypeCode = transaction.ProductTypeCode,
            ProductTypeName = transaction.ProductTypeName,
            VariantCode = transaction.VariantCode,
            VariantName = transaction.VariantName,
            VariantAttributes = string.IsNullOrEmpty(transaction.VariantAttributes)
                ? []
                : JsonSerializer.Deserialize<List<TransactionVariantAttributeItemResult>>(transaction.VariantAttributes, VariantAttributesJson),
            UnitTypeCode = transaction.UnitTypeCode,
            UnitTypeName = transaction.UnitTypeName,
            UnitPrice = transaction.UnitPrice,
            // All null for value from outside the system: an owner's deposit, a consumer's own money.
            FromPartyId = transaction.TransactionParty?.FromPartyId,
            FromPartyType = transaction.TransactionParty?.FromPartyType?.ToString(),
            FromPartyFullName = transaction.TransactionParty?.FromPartyFullName,
            // All null for a purchase: its credits are consumed, not paid to anyone.
            ToPartyId = transaction.TransactionParty?.ToPartyId,
            ToPartyType = transaction.TransactionParty?.ToPartyType?.ToString(),
            ToPartyFullName = transaction.TransactionParty?.ToPartyFullName,
            PaymentType = transaction.TransactionPayment?.PaymentType.ToString(),
            PaymentMethodId = transaction.TransactionPayment?.PaymentMethodId,
            PaymentStatus = transaction.TransactionPayment?.Status.ToString(),
            PayerId = transaction.TransactionPayment?.PayerId,
            PayerType = transaction.TransactionPayment?.PayerType.ToString(),
            CreatedDate = transaction.CreatedDate,
            ModifiedDate = transaction.ModifiedDate,
            Histories = transaction.Histories
                .OrderBy(h => h.CreatedDate)
                .Select(h => new TransactionHistoryItemResult
                {
                    Status = h.Status.ToString(),
                    TransactionType = h.TransactionType.ToString(),
                    ChangedDate = h.CreatedDate
                })
                .ToList()
        };
    }
}
