using System.Security.Cryptography;
using System.Text;
using CmsBlazor.Database.ConsumerIdentity.DbContexts;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.Database.ConsumerIdentity.Enums;
using CmsBlazor.Integration.Smtp.Interfaces;
using CmsBlazor.PublicSite.Security.Extensions;
using CmsBlazor.PublicSite.Security.Interfaces;
using CmsBlazor.PublicSite.Security.Options;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.PublicSite.Security.Services;

public sealed class ConsumerPasswordResetService : IConsumerPasswordResetService
{
    // ASP.NET Core Identity's own UserManager.ResetPasswordTokenPurpose constant is private, but
    // its value is a stable, well-known implementation detail ("ResetPassword") -- this is the
    // standard, widely-used way to call the PUBLIC VerifyUserTokenAsync to check a reset token's
    // validity without consuming it (only ResetPasswordAsync's actual password change is one-shot).
    private const string ResetPasswordTokenPurpose = "ResetPassword";

    private const int OtpValidityMinutes = 5;
    private const int ResetLinkValidityMinutes = 15;

    private static readonly PasswordResetOtpResult GenericOtpFailure =
        new(false, "That code is invalid or has expired. Please try again.");

    private static readonly PasswordResetOtpResult GenericLinkFailure =
        new(false, "This reset link is invalid or has expired. Please request a new one.");

    private readonly UserManager<ConsumerIdentityEntity> _userManager;
    private readonly ConsumerIdentityDbContext _dbContext;
    private readonly IEmailSender _emailSender;
    private readonly PasswordResetOptions _options;

    public ConsumerPasswordResetService(
        UserManager<ConsumerIdentityEntity> userManager,
        ConsumerIdentityDbContext dbContext,
        IEmailSender emailSender,
        PasswordResetOptions options)
    {
        _userManager = userManager;
        _dbContext = dbContext;
        _emailSender = emailSender;
        _options = options;
    }

    public async Task RequestForgotPasswordOtpAsync(string email, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(email);
        // Deliberately a silent no-op for an unknown email -- the caller always sees the same
        // generic "check your email" outcome either way, so this never confirms an account exists.
        if (user == null)
        {
            return;
        }

        var otp = await IssueOtpAsync(user.Id, email, ConsumerOtpPurpose.ForgotPasswordRequest, cancellationToken);
        var html = EmailTemplateRenderer.RenderOtpCodeEmail(
            heading: "Verify it's you",
            introText: "Enter this code to continue resetting your NDIS Pricing Tool password.",
            otpCode: otp,
            expiryMinutes: OtpValidityMinutes);
        await _emailSender.SendAsync(email, "Your verification code", html, cancellationToken);
    }

    public async Task<PasswordResetOtpResult> VerifyForgotPasswordOtpAsync(string email, string otp, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(email);
        if (user == null)
        {
            return GenericOtpFailure;
        }

        if (!await TryConsumeOtpAsync(email, otp, ConsumerOtpPurpose.ForgotPasswordRequest, cancellationToken))
        {
            return GenericOtpFailure;
        }

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        var resetUrl = $"{_options.PublicSiteWebUiBaseUrl.TrimEnd('/')}/reset-password?email={Uri.EscapeDataString(email)}&token={encodedToken}";

        var html = EmailTemplateRenderer.RenderResetPasswordLinkEmail(resetUrl, ResetLinkValidityMinutes);
        await _emailSender.SendAsync(email, "Reset your password", html, cancellationToken);

        return new PasswordResetOtpResult(true, string.Empty);
    }

    public async Task<PasswordResetOtpResult> RequestPasswordResetConfirmationOtpAsync(string email, string token, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(email);
        if (user == null || !await IsResetTokenValidAsync(user, token))
        {
            return GenericLinkFailure;
        }

        var otp = await IssueOtpAsync(user.Id, email, ConsumerOtpPurpose.PasswordResetConfirmation, cancellationToken);
        var html = EmailTemplateRenderer.RenderOtpCodeEmail(
            heading: "Confirm your new password",
            introText: "Enter this code to finish resetting your NDIS Pricing Tool password.",
            otpCode: otp,
            expiryMinutes: OtpValidityMinutes);
        await _emailSender.SendAsync(email, "Your verification code", html, cancellationToken);

        return new PasswordResetOtpResult(true, string.Empty);
    }

    public async Task<PasswordResetOtpResult> ConfirmPasswordResetAsync(string email, string token, string otp, string newPassword, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(email);
        if (user == null)
        {
            return GenericLinkFailure;
        }

        if (!await TryConsumeOtpAsync(email, otp, ConsumerOtpPurpose.PasswordResetConfirmation, cancellationToken))
        {
            return GenericOtpFailure;
        }

        string decodedToken;
        try
        {
            decodedToken = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token));
        }
        catch (FormatException)
        {
            return GenericLinkFailure;
        }

        var result = await _userManager.ResetPasswordAsync(user, decodedToken, newPassword);
        return result.Succeeded
            ? new PasswordResetOtpResult(true, string.Empty)
            : new PasswordResetOtpResult(false, string.Join("; ", result.Errors.Select(e => e.Description)));
    }

    // Verifies the Identity reset token WITHOUT consuming it -- ResetPasswordAsync re-verifies
    // (and then actually consumes, by rotating the security stamp) internally, so calling this
    // first has no side effect on the token's later real use.
    private async Task<bool> IsResetTokenValidAsync(ConsumerIdentityEntity user, string encodedToken)
    {
        string decodedToken;
        try
        {
            decodedToken = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(encodedToken));
        }
        catch (FormatException)
        {
            return false;
        }

        return await _userManager.VerifyUserTokenAsync(user, _userManager.Options.Tokens.PasswordResetTokenProvider, ResetPasswordTokenPurpose, decodedToken);
    }

    private async Task<string> IssueOtpAsync(Guid consumerId, string email, ConsumerOtpPurpose purpose, CancellationToken cancellationToken)
    {
        var otp = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

        _dbContext.ConsumerOtps.Add(new ConsumerOtpEntity
        {
            ConsumerId = consumerId,
            Email = email,
            Purpose = purpose,
            CodeHash = HashOtp(otp),
            ExpiresAt = DateTime.UtcNow.AddMinutes(OtpValidityMinutes)
        });
        await _dbContext.SaveChangesAsync(cancellationToken);

        return otp;
    }

    private async Task<bool> TryConsumeOtpAsync(string email, string otp, ConsumerOtpPurpose purpose, CancellationToken cancellationToken)
    {
        var candidate = await _dbContext.ConsumerOtps
            .Where(o => o.Email == email && o.Purpose == purpose && !o.IsUsed && o.ExpiresAt > DateTime.UtcNow)
            .OrderByDescending(o => o.CreatedDate)
            .FirstOrDefaultAsync(cancellationToken);

        // Constant-time comparison -- same reasoning as PartnerSignature's comparison elsewhere:
        // a code this short-lived is already rate-limited, but there's no reason to pay for a
        // timing side-channel on top of that.
        if (candidate == null || !CryptographicOperations.FixedTimeEquals(HashOtpBytes(otp), Convert.FromHexString(candidate.CodeHash)))
        {
            return false;
        }

        candidate.IsUsed = true;
        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static string HashOtp(string otp) => Convert.ToHexString(HashOtpBytes(otp));

    private static byte[] HashOtpBytes(string otp) => SHA256.HashData(Encoding.UTF8.GetBytes(otp));
}
