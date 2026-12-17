using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Extensions;

// How a credit sale is paid, and by whom.
public sealed record CreditSalePayment(PaymentType PaymentType, Guid? PaymentMethodId, Guid PayerId, PartyType PayerType, string PayerFullName)
{
    // An admin sells, paying the sale's price out of their own budget: no payment method, and the
    // admin is the transaction's From party -- their budget is what pays.
    public static CreditSalePayment FromSellersBudget(Guid adminId, string adminFullName)
        => new(PaymentType.Budget, null, adminId, PartyType.BackOfficeUser, adminFullName);

    // A consumer buys, paying money with one of their own payment methods -- from outside the system,
    // so nobody's balance here pays and the transaction has no From party.
    public static CreditSalePayment ByConsumer(Guid consumerId, PaymentMethodEntity paymentMethod)
        => new(paymentMethod.PaymentType, paymentMethod.Id, consumerId, PartyType.Consumer, null);

    public bool PaidFromBudget => PaymentType == PaymentType.Budget;
}

// A credit sale: a consumer receives points of a Credit product variant, bought with MONEY at the
// variant's price (Quantity = points, Amount = their price, in the Credit type's real currency). Two
// entry points share it, so they can't drift apart:
// - an admin sells in the BackOffice (a deposit) -- paid out of that admin's own budget, in the
//   sale's currency, so any consumer can be sold to, payment method or not;
// - a consumer buys on the PublicSite -- paid with their own money, through one of their own payment
//   methods. No budget is involved: budgets only ever grow through their owner's deposits.
public static class CreditSaleExtensions
{
    // Call INSIDE ICmsUnitOfWork.ExecuteInTransactionAsync, with the repositories of the unit of work
    // the lambda receives; the caller saves. When a budget pays, holds the sale's price on it (in the
    // sale's currency). Adds the Pending transaction with its parties, payment and opening history
    // row -- nothing moves until it is completed. Null when the budget's available balance in that
    // currency doesn't cover the price, with nothing written.
    public static async Task<TransactionEntity> TryCreateCreditSaleAsync<TUserIdentity>(
        this ITransactionRepository<TUserIdentity> transactions,
        IBudgetRepository<TUserIdentity> budgets,
        SellableUnit unit,
        decimal points,
        Guid consumerId,
        string consumerFullName,
        CreditSalePayment payment,
        Guid actingUserId,
        CancellationToken cancellationToken)
        where TUserIdentity : IdentityUser<Guid>
    {
        var transaction = new TransactionEntity
        {
            Status = TransactionStatus.Pending,
            TransactionType = TransactionType.Deposit,
            ReferenceEntityType = TransactionReferenceType.None
        };
        unit.SnapshotInto(transaction, points);

        if (payment.PaidFromBudget
            && !await budgets.TryHoldAsync(LedgerAccount.Budget(payment.PayerId, transaction.CurrencyCode), transaction.Amount, actingUserId, cancellationToken))
        {
            return null;
        }

        // Its parties, payment and opening history row belong to it -- added with it, as one graph.
        transaction.TransactionParty = new TransactionPartyEntity
        {
            FromPartyId = payment.PaidFromBudget ? payment.PayerId : null,
            FromPartyType = payment.PaidFromBudget ? PartyType.BackOfficeUser : null,
            FromPartyFullName = payment.PaidFromBudget ? payment.PayerFullName ?? string.Empty : null,
            ToPartyId = consumerId,
            ToPartyType = PartyType.Consumer,
            ToPartyFullName = consumerFullName ?? string.Empty
        };
        transaction.TransactionPayment = new TransactionPaymentEntity
        {
            PaymentType = payment.PaymentType,
            PaymentMethodId = payment.PaymentMethodId,
            Status = TransactionStatus.Pending,
            PayerId = payment.PayerId,
            PayerType = payment.PayerType
        };
        transaction.Histories.Add(new TransactionHistoryEntity
        {
            Status = TransactionStatus.Pending,
            TransactionType = TransactionType.Deposit
        });

        await transactions.AddAsync(transaction);
        return transaction;
    }
}
