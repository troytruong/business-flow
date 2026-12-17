using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using CmsBlazor.Security.Options;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;

namespace CmsBlazor.Security.Abstracts;

public abstract class BaseTokenService<TUserIdentity, TJwtOptions> where TUserIdentity : IdentityUser<Guid>
    where TJwtOptions : BaseJwtOptions
{
    protected readonly UserManager<TUserIdentity> _userManager;
    protected readonly TJwtOptions _options;

    protected SecurityKey SigningKey => new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SecretKey));

    protected BaseTokenService(
        UserManager<TUserIdentity> userManager,
        TJwtOptions options)
    {
        _userManager = userManager;
        _options = options;
    }

    public virtual async Task<Claim[]> BuildClaimsAsync(TUserIdentity user)
    {
        var roles = await _userManager.GetRolesAsync(user);
        var claims = await _userManager.GetClaimsAsync(user);
        var now = DateTimeOffset.UtcNow;
        var expiresAt = now.AddMinutes(_options.AccessTokenExpirationMinutes);
        Claim[] baseClaims =
        [
            new Claim(JwtRegisteredClaimNames.Aud, _options.Audience),
            new Claim(JwtRegisteredClaimNames.Iss, _options.Issuer),
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.UniqueName, user.UserName!),
            new Claim(JwtRegisteredClaimNames.Email, user.Email!),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()), // Unique token identifier for preventing replay attacks and revocation storing as blacklist, should be stored in database with expiration time
            new Claim(JwtRegisteredClaimNames.Iat, now.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64),
            new Claim(JwtRegisteredClaimNames.Exp, expiresAt.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64)
        ];

        // Emit one role claim per role so IsInRole and role-based policies resolve correctly.
        var roleClaims = roles.Select(role => new Claim(ClaimTypes.Role, role));

        return baseClaims.Concat(roleClaims).Concat(claims).ToArray();
    }

    public virtual string GenerateAccessToken(IEnumerable<Claim> claims, out DateTime expiresAt)
    {
        var credentials = new SigningCredentials(SigningKey, SecurityAlgorithms.HmacSha256);

        expiresAt = claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Exp)?.Value is string expValue
            && long.TryParse(expValue, out var expSeconds)
            ? DateTimeOffset.FromUnixTimeSeconds(expSeconds).UtcDateTime
            : DateTime.UtcNow.AddMinutes(_options.AccessTokenExpirationMinutes);

        var token = new JwtSecurityToken(
            claims: claims,
            issuer: _options.Issuer,
            audience: _options.Audience,
            expires: expiresAt,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public virtual string GenerateRefreshToken()
    {
        var randomBytes = new byte[64];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomBytes);
        return Convert.ToBase64String(randomBytes);
    }

    public virtual ClaimsPrincipal GetClaimsPrincipalFromExpiredToken(string accessToken)
    {
        var tokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateIssuerSigningKey = true,
            ValidateLifetime = false, // Ignore token expiration for this validation
            ValidIssuer = _options.Issuer,
            ValidAudience = _options.Audience,
            IssuerSigningKey = SigningKey
        };
        
        var tokenHandler = new JwtSecurityTokenHandler();
        var claimsPrincipal = tokenHandler.ValidateToken(accessToken, tokenValidationParameters, out var securityToken);

        if (securityToken is not JwtSecurityToken jwtToken ||
            !jwtToken.Header.Alg.Equals(SecurityAlgorithms.HmacSha256, StringComparison.InvariantCultureIgnoreCase))
        {
            throw new SecurityTokenException("Invalid access token.");
        }

        return claimsPrincipal;
    }

    public virtual string HashToken(string token)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToBase64String(bytes);
    }
}