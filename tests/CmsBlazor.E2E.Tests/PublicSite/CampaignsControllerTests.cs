using System.Net;
using CmsBlazor.E2E.Tests.BackOffice;
using CmsBlazor.E2E.Tests.Infrastructure;
using Xunit;
using static CmsBlazor.E2E.Tests.BackOffice.CampaignScenario;
using static CmsBlazor.E2E.Tests.Infrastructure.HttpRequestExtensions;

namespace CmsBlazor.E2E.Tests.PublicSite;

// A consumer's own campaign rewards: what the dashboard shows. Signed-in consumers only, and only
// their own.
[Collection("E2E")]
public sealed class CampaignsControllerTests
{
    private readonly E2EFixture _fx;
    private readonly CampaignScenario _campaigns;

    public CampaignsControllerTests(E2EFixture fixture)
    {
        _fx = fixture;
        _campaigns = new CampaignScenario(fixture);
    }

    [Fact]
    public async Task Mine_lists_the_callers_own_rewards_and_nobody_elses()
    {
        var (_, funderToken) = await _campaigns.CreateFundedAdminAsync(500m);
        var campaign = await _campaigns.CreateCampaignAsync(funderToken);
        try
        {
            await _campaigns.AddRuleAsync(funderToken, campaign.Id, Rule("Everyone", 1, [], Reward("Welcome credits", 30m)));
            await _campaigns.ChangeStatusAsync(funderToken, campaign.Id, "activate");
            var (_, _, token) = await _fx.RegisterAndLoginConsumerAsync();

            await _campaigns.ProcessAsync();

            using var mineResponse = await _fx.PublicSiteApi.SendAsync(NewAuthorizedRequest(HttpMethod.Get, "/api/campaigns/v1/mine?pageSize=500", token));
            Assert.Equal(HttpStatusCode.OK, mineResponse.StatusCode);
            var reward = Assert.Single(await ReadMineAsync(mineResponse));
            Assert.Equal(campaign.Name, reward.CampaignName);
            Assert.Equal("Welcome credits", reward.RewardName);
            Assert.Equal(30m, reward.Points);
            Assert.Equal("Granted", reward.Status);
            Assert.NotNull(reward.GrantedAt);

            // The fixture's own consumer registered long before this campaign ran -- nothing of theirs.
            using var otherResponse = await _fx.PublicSiteApi.SendAsync(NewAuthorizedRequest(HttpMethod.Get, "/api/campaigns/v1/mine?pageSize=500", _fx.ConsumerAccessToken));
            Assert.DoesNotContain(await ReadMineAsync(otherResponse), r => r.Id == reward.Id);

            using var anonymousResponse = await _fx.PublicSiteApi.GetAsync("/api/campaigns/v1/mine?pageSize=500");
            Assert.Equal(HttpStatusCode.Unauthorized, anonymousResponse.StatusCode);
        }
        finally
        {
            await _campaigns.EndQuietlyAsync(campaign.Id);
        }
    }

    private static async Task<List<MyRewardDto>> ReadMineAsync(HttpResponseMessage response)
        => (await PaginatedData<MyRewardDto>.ReadAsync(response)).Items;

    private sealed class MyRewardDto
    {
        public Guid Id { get; set; }
        public string CampaignName { get; set; } = string.Empty;
        public string RewardName { get; set; } = string.Empty;
        public decimal Points { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime? GrantedAt { get; set; }
    }
}
