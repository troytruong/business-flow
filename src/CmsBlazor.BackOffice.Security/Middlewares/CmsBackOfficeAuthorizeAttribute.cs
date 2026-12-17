using CmsBlazor.BackOffice.Security.Enums;
using CmsBlazor.BackOffice.Security.Options;
using CmsBlazor.Security.Middlewares;
using CmsBlazor.Security.Options;
using Microsoft.Extensions.DependencyInjection;

namespace CmsBlazor.BackOffice.Security.Middlewares;

public sealed class CmsBackOfficeAuthorizeAttribute : BaseCmsAuthorizeAttribute
{
    public CmsBackOfficeAuthorizeAttribute(params BackOfficeRoles[] roles)
        : base(roles.Select(role => role.ToString()).ToArray())
    {
    }

    protected override BaseJwtOptions GetJwtOptions(IServiceProvider serviceProvider)
        => serviceProvider.GetRequiredService<JwtOptions>();
}
