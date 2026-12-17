namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.Engine;

// What one run of the campaign engine did.
public sealed class CampaignRunResult
{
    // Campaigns whose end passed, marked Ended.
    public int ClosedCampaigns { get; set; }

    // New trigger events recorded (registrations discovered).
    public int DiscoveredEvents { get; set; }

    // Trigger events evaluated against every campaign.
    public int EvaluatedEvents { get; set; }

    // Redemptions issued Pending, and issued Declined because a limit was reached.
    public int IssuedRedemptions { get; set; }
    public int DeclinedRedemptions { get; set; }

    // Redemptions paid out by a Reward transaction.
    public int GrantedRedemptions { get; set; }

    // Redemptions still waiting to be paid after this run (budget short, paused, or not priced).
    public int PendingRedemptions { get; set; }
}
