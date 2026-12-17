using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.Models.Responses.DTOs.Transformations;

public static class MyPaymentMethodTransformationExtensions
{
    // In-memory: the enum .ToString() calls can't be combined with EF's enum-to-string conversion
    // inside one server-translated projection.
    public static MyPaymentMethodItemResult ToMyItemResult(this PaymentMethodEntity paymentMethod)
        => new()
        {
            Id = paymentMethod.Id,
            PaymentType = paymentMethod.PaymentType.ToString(),
            Status = paymentMethod.Status.ToString(),
            DisplayName = paymentMethod.DisplayName,
            CreatedDate = paymentMethod.CreatedDate,
            ModifiedDate = paymentMethod.ModifiedDate
        };
}
