using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses.DTOs;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.BackOffice.Transactions.QueryExtensions;

// Shared by GetPaymentMethodsQueryHandler and GetMyPaymentMethodsQueryHandler -- they differ only in
// how they decide the owner, not in what they return.
public static class PaymentMethodQueryExtensions
{
    // The owner's payment methods, newest first.
    public static IQueryable<PaymentMethodEntity> OwnedBy(this IQueryable<PaymentMethodEntity> paymentMethods, PartyType ownerType, Guid ownerId)
        => paymentMethods
            .Where(p => p.OwnerId == ownerId && p.OwnerType == ownerType);

    public static IQueryable<PaymentMethodItemResult> ToItemResultQueryable(this IQueryable<PaymentMethodEntity> paymentMethods)
        => paymentMethods.Select(p => new PaymentMethodItemResult
        {
            Id = p.Id,
            OwnerId = p.OwnerId,
            OwnerType = p.OwnerType.ToString(),
            PaymentType = p.PaymentType.ToString(),
            Status = p.Status.ToString(),
            DisplayName = p.DisplayName,
            CreatedDate = p.CreatedDate,
            ModifiedDate = p.ModifiedDate
        });
}
