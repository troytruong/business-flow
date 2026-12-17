using CmsBlazor.Integration.HangFireProvider.Interfaces;
using CmsBlazor.Integration.HangFireProvider.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CmsBlazor.Integration.HangFireProvider.Extensions;

public static class ServiceCollectionExtension
{
    // HangFireService depends on IBackgroundJobClient/IRecurringJobManager, which AddHangfire(...)
    // registers — call this after builder.Services.AddHangfire(...) in Program.cs.
    public static void AddHangFireProvider(this IServiceCollection services)
    {
        services.AddScoped<IHangFireService, HangFireService>();
    }
}
