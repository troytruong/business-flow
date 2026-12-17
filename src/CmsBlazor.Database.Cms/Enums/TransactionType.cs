using System.Text.Json.Serialization;

namespace CmsBlazor.Database.Cms.Enums;

// What a TransactionEntity is FOR. It carries no balance semantics: whatever the type, the From
// party of its TransactionPartyEntity pays and the To party receives, and Amount is always stored
// positive, exactly like CreditHistoryEntity.
//
// Only Deposit is created by any flow today. Two members need care before anyone starts using them:
// - Withdraw has no counterparty: every party is a Consumer or a BackOfficeUser, and money leaving
//   the system needs a party outside it. Adding one means extending PartyType and the settlement
//   dispatch, not just creating Withdraw transactions.
// - Void is a REVERSAL of an already-Completed transaction, recorded as a new transaction with the
//   parties swapped. Stopping a transaction that has not completed is TransactionStatus.Cancelled.
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TransactionType
{
    Deposit,
    Withdraw,
    Transfer,
    Paid,
    Refund,
    Return,
    Void,

    // A campaign reward redemption paid out: credits from the campaign's funder (their budget pays
    // the Credit price in the campaign's currency) to the consumer, created directly as Completed.
    Reward
}
