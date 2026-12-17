using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using CmsBlazor.BackOffice.Security.Middlewares;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Identity.WebApi.Models;
using CmsBlazor.Security.Interfaces;
using CmsBlazor.Security.Middlewares;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;

namespace CmsBlazor.Identity.WebApi.Controllers;

[ApiController]
[Route("api/backoffice/auth")]
[EnableRateLimiting("auth")]
public class BackOfficeAuthController : ControllerBase
{
    private const string LoginProvider = "CmsBlazor";
    private const string RefreshTokenName = "RefreshToken";

    private readonly UserManager<BackOfficeIdentityEntity> _userManager;
    private readonly ITokenService<BackOfficeIdentityEntity> _tokenService;
    
    public BackOfficeAuthController(
        UserManager<BackOfficeIdentityEntity> userManager,
        ITokenService<BackOfficeIdentityEntity> tokenService)
    {
        _userManager = userManager;
        _tokenService = tokenService;
    }

    [HttpPost("login")]
    [CmsPartnerAuthorize("backoffice.auth.login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user == null)
            return Unauthorized("Invalid credentials.");

        var valid = await _userManager.CheckPasswordAsync(user, request.Password);
        if (!valid)
            return Unauthorized("Invalid credentials.");

        var claims = await _tokenService.BuildClaimsAsync(user);
        var accessToken = _tokenService.GenerateAccessToken(claims, out var expiresAt);
        var refreshToken = _tokenService.GenerateRefreshToken();

        await _userManager.SetAuthenticationTokenAsync(
            user, LoginProvider, RefreshTokenName, _tokenService.HashToken(refreshToken));

        return Ok(new AuthTokenResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresAt = expiresAt
        });
    }

    [HttpPost("refresh")]
    [CmsBackOfficeAuthorize]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest request)
    {
        ClaimsPrincipal principal;
        try
        {
            principal = _tokenService.GetClaimsPrincipalFromExpiredToken(request.AccessToken);
        }
        catch (SecurityTokenException)
        {
            return Unauthorized("Invalid access token.");
        }

        var userId = principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
                  ?? principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized("Invalid access token.");

        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
            return Unauthorized("User not found.");

        var storedHash = await _userManager.GetAuthenticationTokenAsync(
            user, LoginProvider, RefreshTokenName);
        if (storedHash != _tokenService.HashToken(request.RefreshToken))
            return Unauthorized("Invalid refresh token.");

        var claims = await _tokenService.BuildClaimsAsync(user);
        var newAccessToken = _tokenService.GenerateAccessToken(claims, out var expiresAt);
        var newRefreshToken = _tokenService.GenerateRefreshToken();

        await _userManager.SetAuthenticationTokenAsync(
            user, LoginProvider, RefreshTokenName, _tokenService.HashToken(newRefreshToken));

        return Ok(new AuthTokenResponse
        {
            AccessToken = newAccessToken,
            RefreshToken = newRefreshToken,
            ExpiresAt = expiresAt
        });
    }

    [HttpPost("revoke")]
    [CmsBackOfficeAuthorize]
    public async Task<IActionResult> Revoke([FromBody] RevokeTokenRequest request)
    {
        ClaimsPrincipal principal;
        try
        {
            principal = _tokenService.GetClaimsPrincipalFromExpiredToken(request.AccessToken);
        }
        catch (SecurityTokenException)
        {
            return Unauthorized("Invalid access token.");
        }

        var userId = principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
                  ?? principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized("Invalid access token.");

        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
            return NotFound("User not found.");

        var storedHash = await _userManager.GetAuthenticationTokenAsync(
            user, LoginProvider, RefreshTokenName);
        if (storedHash != _tokenService.HashToken(request.RefreshToken))
            return Unauthorized("Invalid refresh token.");

        await _userManager.RemoveAuthenticationTokenAsync(user, LoginProvider, RefreshTokenName);
        return Ok(new { Message = "Token revoked successfully." });
    }
}
