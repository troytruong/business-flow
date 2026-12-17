using CmsBlazor.Integration.Smtp.Interfaces;
using CmsBlazor.Integration.Smtp.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CmsBlazor.Integration.Smtp.Extensions;

public static class ServiceCollectionExtension
{
    public static void AddSmtpEmailSender(this IServiceCollection services, SmtpOptions options)
    {
        services.AddSingleton(options);
        services.AddSingleton<IEmailSender, SmtpEmailSender>();
    }
}
