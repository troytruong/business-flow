using CmsBlazor.Integration.SignalR.Hubs;
using CmsBlazor.Integration.SignalR.Interfaces;
using CmsBlazor.Integration.SignalR.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace CmsBlazor.Integration.SignalR.Extensions;

public static class ServiceCollectionExtension
{
    // Also registers IEstimationSharingInviteNotifier -- it shares this same AddSignalR()/Hub
    // rather than needing its own (see EstimationSharingInviteNotifier's comment), so there's no
    // separate "AddEstimationSharingRealtime" to call alongside this one.
    public static void AddEstimationExportRealtime(this IServiceCollection services)
    {
        services.AddSignalR();
        services.AddSingleton<IEstimationExportNotifier, EstimationExportNotifier>();
        services.AddSingleton<IEstimationSharingInviteNotifier, EstimationSharingInviteNotifier>();
    }

    // Route is fixed (not configurable) -- it's an internal server-to-server contract between
    // this host and PublicSite.WebUI's own HubConnection, never called directly by a browser.
    public static void MapEstimationExportHub(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapHub<EstimationExportHub>("/hubs/estimation-export");
    }
}
