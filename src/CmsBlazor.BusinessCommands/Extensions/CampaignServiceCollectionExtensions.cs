using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Engine;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Triggers;
using Microsoft.Extensions.DependencyInjection;

namespace CmsBlazor.BusinessCommands.Extensions;

public static class CampaignServiceCollectionExtensions
{
    // The campaign engine and what it runs on -- used by BackOffice.WebApi and the function-test
    // fixture alike. One ICampaignTrigger per CampaignTriggerType a rule may react to: register a new
    // trigger HERE, and only here.
    public static IServiceCollection AddCampaignEngine(this IServiceCollection services)
    {
        services.AddScoped<ICampaignTrigger, ConsumerRegisteredTrigger>();
        services.AddScoped<CampaignTriggerRegistry>();

        services.AddScoped<RewardIssuer>();
        services.AddScoped<RewardPayer>();
        services.AddScoped<CampaignTriggerPipeline>();
        services.AddScoped<CampaignEngine>();
        return services;
    }
}
