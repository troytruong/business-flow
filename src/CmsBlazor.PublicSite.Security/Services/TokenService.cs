using System.Security.Claims;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.PublicSite.Security.Options;
using CmsBlazor.Security.Abstracts;
using CmsBlazor.Security.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.PublicSite.Security.Services;
public sealed class TokenService : BaseTokenService<ConsumerIdentityEntity, JwtOptions>,
ITokenService<ConsumerIdentityEntity>
{
    // Not a JwtRegisteredClaimNames member -- BaseTokenService's shared claim set (used by
    // BackOffice admins too) only carries UserName/Email, and ConsumerIdentityEntity.FullName is
    // consumer-specific. PublicSite.WebUI's AccountEndpoints.SignInAsync reads this exact string
    // back out of the JWT to show the consumer's real name (e.g. on /profile) -- it can't
    // reference this class/project (headless boundary), so the literal is duplicated there too.
    public const string FullNameClaimType = "full_name";

    public TokenService(
        UserManager<ConsumerIdentityEntity> userManager,
        JwtOptions options) : base(userManager, options)
    {
    }

    public override async Task<Claim[]> BuildClaimsAsync(ConsumerIdentityEntity user)
    {
        var baseClaims = await base.BuildClaimsAsync(user);
        return [.. baseClaims, new Claim(FullNameClaimType, user.FullName)];
    }
}
