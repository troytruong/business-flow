using System.Security.Cryptography;
using System.Text;
using CmsBlazor.Database.ConsumerIdentity.DbContexts;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.Database.ConsumerIdentity.Enums;
using CmsBlazor.Integration.Smtp.Interfaces;
using CmsBlazor.PublicSite.Security.Extensions;
using CmsBlazor.PublicSite.Security.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.PublicSite.Security.Services;

public sealed class ConsumerRegistrationVerificationService : IConsumerRegistrationVerificationService
{
    private const int OtpValidityMinutes = 5;

    // Long enough for the consumer to finish filling out the rest of the registration form after
    // verifying their email -- unlike the OTP itself, this is never typed in by a human.
    private const int VerificationTokenValidityMinutes = 30;

    private static readonly RegistrationOtpResult GenericOtpFailure =
        new(false, "That code is invalid or has expired. Please try again.");

    private readonly UserManager<ConsumerIdentityEntity> _userManager;
    private readonly ConsumerIdentityDbContext _dbContext;
    private readonly IEmailSender _emailSender;

    public ConsumerRegistrationVerificationService(
        UserManager<ConsumerIdentityEntity> userManager,
        ConsumerIdentityDbContext dbContext,
        IEmailSender emailSender)
    {
        _userManager = userManager;
        _dbContext = dbContext;
        _emailSender = emailSender;
    }

    public async Task<RegistrationOtpResult> RequestRegistrationOtpAsync(string email, CancellationToken cancellationToken = default)
    {
        // Unlike forgot-password, there's no enumeration concern to preserve here -- Register's
        // own UserManager.CreateAsync already reveals a duplicate email today, so failing fast at
        // this earlier step tells the consumer nothing they couldn't already learn by submitting
        // the full form.
        var existing = await _userManager.FindByEmailAsync(email);
        if (existing != null)
        {
            return new RegistrationOtpResult(false, "This email is already registered.");
        }

        var otp = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        _dbContext.ConsumerOtps.Add(new ConsumerOtpEntity
        {
            ConsumerId = null,
            Email = email,
            Purpose = ConsumerOtpPurpose.RegistrationEmailOtp,
            CodeHash = HashSecret(otp),
            ExpiresAt = DateTime.UtcNow.AddMinutes(OtpValidityMinutes)
        });
        await _dbContext.SaveChangesAsync(cancellationToken);

        var html = EmailTemplateRenderer.RenderOtpCodeEmail(
            heading: "Verify your email",
            introText: "Enter this code to verify your email and finish creating your NDIS Pricing Tool account.",
            otpCode: otp,
            expiryMinutes: OtpValidityMinutes);
        await _emailSender.SendAsync(email, "Your verification code", html, cancellationToken);

        return new RegistrationOtpResult(true, string.Empty);
    }

    public async Task<RegistrationOtpVerifyResult> VerifyRegistrationOtpAsync(string email, string otp, CancellationToken cancellationToken = default)
    {
        if (!await TryConsumeAsync(email, otp, ConsumerOtpPurpose.RegistrationEmailOtp, cancellationToken))
        {
            return new RegistrationOtpVerifyResult(false, GenericOtpFailure.Error, string.Empty);
        }

        var verificationToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        _dbContext.ConsumerOtps.Add(new ConsumerOtpEntity
        {
            ConsumerId = null,
            Email = email,
            Purpose = ConsumerOtpPurpose.RegistrationEmailVerified,
            CodeHash = HashSecret(verificationToken),
            ExpiresAt = DateTime.UtcNow.AddMinutes(VerificationTokenValidityMinutes)
        });
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new RegistrationOtpVerifyResult(true, string.Empty, verificationToken);
    }

    public async Task<bool> ConsumeRegistrationVerificationTokenAsync(string email, string verificationToken, CancellationToken cancellationToken = default)
    {
        return await TryConsumeAsync(email, verificationToken, ConsumerOtpPurpose.RegistrationEmailVerified, cancellationToken);
    }

    private async Task<bool> TryConsumeAsync(string email, string secret, ConsumerOtpPurpose purpose, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(secret))
        {
            return false;
        }

        var candidate = await _dbContext.ConsumerOtps
            .Where(o => o.Email == email && o.Purpose == purpose && !o.IsUsed && o.ExpiresAt > DateTime.UtcNow)
            .OrderByDescending(o => o.CreatedDate)
            .FirstOrDefaultAsync(cancellationToken);

        // Constant-time comparison -- same reasoning as ConsumerPasswordResetService's own OTP
        // check and PartnerSignature's comparison elsewhere.
        if (candidate == null || !CryptographicOperations.FixedTimeEquals(HashSecretBytes(secret), Convert.FromHexString(candidate.CodeHash)))
        {
            return false;
        }

        candidate.IsUsed = true;
        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static string HashSecret(string secret) => Convert.ToHexString(HashSecretBytes(secret));

    private static byte[] HashSecretBytes(string secret) => SHA256.HashData(Encoding.UTF8.GetBytes(secret));
}
