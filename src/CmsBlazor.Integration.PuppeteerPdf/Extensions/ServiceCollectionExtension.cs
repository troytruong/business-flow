using CmsBlazor.Integration.PuppeteerPdf.Interfaces;
using CmsBlazor.Integration.PuppeteerPdf.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CmsBlazor.Integration.PuppeteerPdf.Extensions;

public static class ServiceCollectionExtension
{
    public static void AddPuppeteerPdfRendering(this IServiceCollection services, PuppeteerPdfOptions options)
    {
        services.AddSingleton(options);
        services.AddSingleton<IHtmlToPdfRenderer, PuppeteerHtmlToPdfRenderer>();
    }
}
