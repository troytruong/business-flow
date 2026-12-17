using CmsBlazor.BackOffice.Security.Options;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Security.Abstracts;
using CmsBlazor.Security.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.BackOffice.Security.Services;
public sealed class TokenService : BaseTokenService<BackOfficeIdentityEntity, JwtOptions>,
ITokenService<BackOfficeIdentityEntity>
{
    public TokenService(
        UserManager<BackOfficeIdentityEntity> userManager,
        JwtOptions options) : base(userManager, options)
    {
    }
}
