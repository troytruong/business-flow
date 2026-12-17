using System.Text.Json.Serialization;

namespace CmsBlazor.Database.Cms.Enums;

// Names the table TransactionEntity.ReferenceEntityId points into -- the thing being paid for (for
// a purchase, what was bought: an Estimation). There is deliberately no foreign key behind the pair:
// one id column points into whichever table this names. None means nothing is referenced (an admin
// credit deposit settles nothing but itself).
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TransactionReferenceType
{
    None,
    Estimation,
    Credit,

    // A RewardRedemptionEntity -- what a Reward transaction paid out.
    RewardRedemption
}
