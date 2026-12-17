using System.Text.Json.Serialization;

namespace CmsBlazor.Database.Cms.Enums;

// Which identity database a party id points into: a consumer is in cms_consumer, a back-office admin
// in cms_backoffice. The transaction, payment-method and balance rows naming them all live in
// cms_blazor, between the two. No foreign key can span databases, so an id is only meaningful
// qualified by its type -- the same reasoning as TransactionEntity.ReferenceEntityType.
//
// Reused for payment-method ownership too (PaymentMethodEntity.OwnerType), since "who owns this"
// has exactly the same two answers. TransactionStatus is likewise shared by two entities here.
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PartyType
{
    Consumer,
    BackOfficeUser
}
