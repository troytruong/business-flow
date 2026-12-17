using System.Security.Claims;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.Security.Interfaces;

public interface ITokenService<TUserIdentity> where TUserIdentity : IdentityUser<Guid>
{
    string GenerateAccessToken(IEnumerable<Claim> claims, out DateTime expiresAt);
    string GenerateRefreshToken();
    ClaimsPrincipal GetClaimsPrincipalFromExpiredToken(string accessToken);
    string HashToken(string token);
    Task<Claim[]> BuildClaimsAsync(TUserIdentity user);
}
