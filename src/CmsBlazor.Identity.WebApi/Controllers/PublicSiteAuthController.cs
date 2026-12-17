using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using CmsBlazor.Database.ConsumerIdentity.DbContexts;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.Database.ConsumerIdentity.Enums;
using CmsBlazor.Identity.WebApi.Models;
using CmsBlazor.PublicSite.Security.Enums;
using CmsBlazor.PublicSite.Security.Interfaces;
using CmsBlazor.PublicSite.Security.Middlewares;
using CmsBlazor.Security.Interfaces;
using CmsBlazor.Security.Middlewares;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;

namespace CmsBlazor.Identity.WebApi.Controllers;

[ApiController]
[Route("api/publicsite/auth")]
[EnableRateLimiting("auth")]
public class PublicSiteAuthController : ControllerBase
{
    private const string LoginProvider = "CmsBlazor";
    private const string RefreshTokenName = "RefreshToken";

    private readonly UserManager<ConsumerIdentityEntity> _userManager;
    private readonly ITokenService<ConsumerIdentityEntity> _tokenService;
    private readonly IConsumerPasswordResetService _passwordResetService;
    private readonly IConsumerRegistrationVerificationService _registrationVerificationService;
    private readonly ConsumerIdentityDbContext _consumerDbContext;

    public PublicSiteAuthController(
        UserManager<ConsumerIdentityEntity> userManager,
        ITokenService<ConsumerIdentityEntity> tokenService,
        IConsumerPasswordResetService passwordResetService,
        IConsumerRegistrationVerificationService registrationVerificationService,
        ConsumerIdentityDbContext consumerDbContext)
    {
        _userManager = userManager;
        _tokenService = tokenService;
        _passwordResetService = passwordResetService;
        _registrationVerificationService = registrationVerificationService;
        _consumerDbContext = consumerDbContext;
    }

    // Step 1 of registration email verification: consumer submits the email they intend to
    // register with, and (unless it's already registered) gets an OTP emailed to it.
    [HttpPost("register/send-otp")]
    [CmsPartnerAuthorize("publicsite.auth.register")]
    public async Task<IActionResult> SendRegistrationOtp([FromBody] RequestRegistrationOtpRequest request)
    {
        var result = await _registrationVerificationService.RequestRegistrationOtpAsync(request.Email);
        return result.Success ? Ok(new { Message = "A verification code has been sent to your email." }) : BadRequest(result.Error);
    }

    // Step 2: consumer submits that OTP; on success gets back an opaque VerificationToken that
    // Register.razor carries into the final Register call (see RegisterRequest.VerificationToken).
    [HttpPost("register/verify-otp")]
    [CmsPartnerAuthorize("publicsite.auth.register")]
    public async Task<IActionResult> VerifyRegistrationOtp([FromBody] VerifyRegistrationOtpRequest request)
    {
        var result = await _registrationVerificationService.VerifyRegistrationOtpAsync(request.Email, request.Otp);
        return result.Success ? Ok(new { VerificationToken = result.VerificationToken }) : BadRequest(result.Error);
    }

    [HttpPost("register")]
    [CmsPartnerAuthorize("publicsite.auth.register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        // The consumer picks their own role on the registration form -- validated against the enum's
        // own member names (not a bare Enum.TryParse, which would also accept a numeric string like
        // "0") rather than trusting the posted string outright. Same reasoning as
        // ConsumerRequestValidation.AssignableConsumerRoles on the BackOffice side, but this
        // controller talks to ConsumerIdentityDbContext directly and has no reference to
        // BusinessCommands, so it can't share that list.
        var assignableRoles = Enum.GetNames<ConsumerRoles>();
        if (!assignableRoles.Contains(request.Role, StringComparer.Ordinal))
            return BadRequest($"Role must be one of: {string.Join(", ", assignableRoles)}.");

        // Both required, not just recorded -- registration is rejected outright unless the consumer
        // has ticked both consent checkboxes (Register.razor).
        if (!request.AllowAdminContact)
            return BadRequest("You must allow an admin to contact you to create an account.");
        if (!request.AcceptPrivacyPolicy)
            return BadRequest("You must accept the privacy policy to create an account.");

        // Consumes (one-shot) the token issued by VerifyRegistrationOtp -- an account can never be
        // created without a still-valid, unused proof that this exact email was just verified.
        if (!await _registrationVerificationService.ConsumeRegistrationVerificationTokenAsync(request.Email, request.VerificationToken))
            return BadRequest("Please verify your email before creating an account.");

        var user = new ConsumerIdentityEntity
        {
            ClientId = await _consumerDbContext.GenerateNextConsumerClientIdAsync(),
            UserName = request.Email,
            Email = request.Email,
            FullName = request.FullName,
            CreatedDate = DateTime.UtcNow
        };

        var result = await _userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
            return BadRequest(string.Join("; ", result.Errors.Select(e => e.Description)));

        await _userManager.AddToRoleAsync(user, request.Role);

        // Both consents are recorded as OptIn at the moment of registration -- there's no "opt out
        // at signup" path, only later via the consumer's own profile (not built yet) or a future
        // BackOffice action. RecordInitialConsent writes both the "current status" row and its
        // matching first history row for each type; UserManager.CreateAsync above already saved
        // `user` itself, but knows nothing about ConsumerConsentEntity, so this needs its own
        // SaveChangesAsync.
        RecordInitialConsent(user.Id, ConsumerConsentType.AdminContact);
        RecordInitialConsent(user.Id, ConsumerConsentType.PrivacyPolicy);
        await _consumerDbContext.SaveChangesAsync();

        return Ok(new { user.Id, user.Email });
    }

    private void RecordInitialConsent(Guid consumerId, ConsumerConsentType consentType)
    {
        var now = DateTime.UtcNow;

        _consumerDbContext.ConsumerConsents.Add(new ConsumerConsentEntity
        {
            Id = Guid.NewGuid(),
            ConsumerId = consumerId,
            ConsentType = consentType,
            Status = ConsumerConsentStatus.OptIn,
            InteractionDate = now,
            CreatedDate = now
        });

        switch (consentType)
        {
            case ConsumerConsentType.AdminContact:
                _consumerDbContext.ConsumerAdminContactConsentHistories.Add(new ConsumerAdminContactConsentHistoryEntity
                {
                    Id = Guid.NewGuid(),
                    ConsumerId = consumerId,
                    Status = ConsumerConsentStatus.OptIn,
                    InteractionDate = now,
                    CreatedDate = now
                });
                break;
            case ConsumerConsentType.PrivacyPolicy:
                _consumerDbContext.ConsumerPrivacyPolicyConsentHistories.Add(new ConsumerPrivacyPolicyConsentHistoryEntity
                {
                    Id = Guid.NewGuid(),
                    ConsumerId = consumerId,
                    Status = ConsumerConsentStatus.OptIn,
                    InteractionDate = now,
                    CreatedDate = now
                });
                break;
        }
    }

    [HttpPost("login")]
    [CmsPartnerAuthorize("publicsite.auth.login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user == null)
            return Unauthorized("Invalid credentials.");

        var valid = await _userManager.CheckPasswordAsync(user, request.Password);
        if (!valid)
            return Unauthorized("Invalid credentials.");

        // An admin-set temporary password (ResetConsumerPasswordCommandHandler) only works for a
        // limited window -- past it, the consumer must ask an admin for a fresh one rather than
        // an indefinitely-valid password nobody was ever forced to change.
        if (user.MustChangePassword && user.TemporaryPasswordExpiresAt is { } expiresAt && expiresAt < DateTime.UtcNow)
            return Unauthorized("Your temporary password has expired. Please ask an administrator to reset it again.");

        var claims = await _tokenService.BuildClaimsAsync(user);
        var accessToken = _tokenService.GenerateAccessToken(claims, out var accessTokenExpiresAt);
        var refreshToken = _tokenService.GenerateRefreshToken();

        await _userManager.SetAuthenticationTokenAsync(
            user, LoginProvider, RefreshTokenName, _tokenService.HashToken(refreshToken));

        return Ok(new AuthTokenResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresAt = accessTokenExpiresAt,
            MustChangePassword = user.MustChangePassword
        });
    }

    [HttpPost("refresh")]
    [CmsPublicSiteAuthorize]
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
    [CmsPublicSiteAuthorize]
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

    // Step 1 of forgot-password: always reports success, whether or not the email belongs to a
    // real account -- IConsumerPasswordResetService only actually sends anything for a real one.
    [HttpPost("forgot-password")]
    [CmsPartnerAuthorize("publicsite.auth.forgotpassword")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request)
    {
        await _passwordResetService.RequestForgotPasswordOtpAsync(request.Email);
        return Ok(new { Message = "If that email is registered, a verification code has been sent." });
    }

    // Step 2: verifying this OTP is what actually triggers the reset-link email.
    [HttpPost("forgot-password/verify-otp")]
    [CmsPartnerAuthorize("publicsite.auth.forgotpassword.verify")]
    public async Task<IActionResult> VerifyForgotPasswordOtp([FromBody] VerifyForgotPasswordOtpRequest request)
    {
        var result = await _passwordResetService.VerifyForgotPasswordOtpAsync(request.Email, request.Otp);
        return result.Success ? Ok(new { Message = "A password reset link has been sent to your email." }) : BadRequest(result.Error);
    }

    // Step 3: the browser calls this as soon as it lands on the reset-password page (from the
    // emailed link) -- validates the link is still live and sends the second, confirmation OTP.
    [HttpPost("reset-password/send-otp")]
    [CmsPartnerAuthorize("publicsite.auth.resetpassword.otp")]
    public async Task<IActionResult> RequestPasswordResetOtp([FromBody] RequestPasswordResetOtpRequest request)
    {
        var result = await _passwordResetService.RequestPasswordResetConfirmationOtpAsync(request.Email, request.Token);
        return result.Success ? Ok(new { Message = "A verification code has been sent to your email." }) : BadRequest(result.Error);
    }

    // Step 4: verifies the second OTP and actually changes the password via the Identity reset
    // token from step 2's link -- both must still be valid.
    [HttpPost("reset-password")]
    [CmsPartnerAuthorize("publicsite.auth.resetpassword")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request)
    {
        var result = await _passwordResetService.ConfirmPasswordResetAsync(request.Email, request.Token, request.Otp, request.NewPassword);
        return result.Success ? Ok(new { Message = "Your password has been reset successfully." }) : BadRequest(result.Error);
    }

    // Called by the WebUI's forced /change-password page, right after a login whose response had
    // MustChangePassword=true. Gated by the consumer's OWN (freshly-issued, not expired) access
    // token via [CmsPublicSiteAuthorize] -- no partner gate, no OTP: they already proved who they
    // are by logging in with the password an admin just set for them moments ago.
    [HttpPut("change-password")]
    [CmsPublicSiteAuthorize]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        var userId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
                  ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized("Invalid access token.");

        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
            return NotFound("User not found.");

        // Required even though the caller already holds a valid access token -- a logged-in
        // session isn't proof of intent to change the password (a shared device, an XSS'd token,
        // an unattended tab). This is the same check for both the voluntary "update my password"
        // path and the forced post-admin-reset path: in the latter case CurrentPassword is just
        // the temporary password they used to log in moments ago, so it's never a real burden.
        var currentPasswordValid = await _userManager.CheckPasswordAsync(user, request.CurrentPassword);
        if (!currentPasswordValid)
            return BadRequest("Current password is incorrect.");

        var removeResult = await _userManager.RemovePasswordAsync(user);
        if (!removeResult.Succeeded)
            return BadRequest(string.Join("; ", removeResult.Errors.Select(e => e.Description)));

        var addResult = await _userManager.AddPasswordAsync(user, request.NewPassword);
        if (!addResult.Succeeded)
            return BadRequest(string.Join("; ", addResult.Errors.Select(e => e.Description)));

        user.MustChangePassword = false;
        user.TemporaryPasswordExpiresAt = null;
        await _userManager.UpdateAsync(user);

        return Ok(new { Message = "Your password has been changed successfully." });
    }
}
