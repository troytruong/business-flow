using CmsBlazor.PublicSite.Security.Enums;
using CmsBlazor.PublicSite.Security.Options;
using CmsBlazor.Security.Middlewares;
using CmsBlazor.Security.Options;
using Microsoft.Extensions.DependencyInjection;

namespace CmsBlazor.PublicSite.Security.Middlewares;

public sealed class CmsPublicSiteAuthorizeAttribute : BaseCmsAuthorizeAttribute
{
    public CmsPublicSiteAuthorizeAttribute(params ConsumerRoles[] roles)
        : base(roles.Select(role => role.ToString()).ToArray())
    {
    }

    protected override BaseJwtOptions GetJwtOptions(IServiceProvider serviceProvider)
        => serviceProvider.GetRequiredService<JwtOptions>();
}
