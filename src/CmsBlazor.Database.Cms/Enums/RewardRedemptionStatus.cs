using System.Text.Json.Serialization;

namespace CmsBlazor.Database.Cms.Enums;

// Where one reward redemption stands:
//   Pending   -- earned, not paid out yet (also while the funder's budget is short; retried);
//   Granted   -- paid out by its Reward transaction (TransactionId is set exactly then);
//   Declined  -- earned when the campaign's limit was already reached, so never paid;
//   Cancelled -- an admin cancelled it while it was still Pending.
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum RewardRedemptionStatus
{
    Pending,
    Granted,
    Declined,
    Cancelled
}
