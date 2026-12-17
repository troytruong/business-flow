namespace CmsBlazor.PublicSite.Security.Interfaces;

public sealed record PasswordResetOtpResult(bool Success, string Error);

// The forgot-password flow, front to back:
//   1. RequestForgotPasswordOtpAsync  -- consumer submits their email; if it belongs to a real
//      account, they get an emailed OTP.
//   2. VerifyForgotPasswordOtpAsync   -- consumer submits that OTP; on success, a reset-password
//      LINK (an ASP.NET Identity password-reset token embedded in a URL, expiring in 15 minutes)
//      is emailed.
//   3. RequestPasswordResetConfirmationOtpAsync -- the consumer's browser lands on the reset page
//      (from the link); this validates the token is still live and sends a SECOND, independent
//      OTP to confirm the consumer still owns the inbox right before the password actually changes.
//   4. ConfirmPasswordResetAsync -- consumer submits that second OTP plus their new password.
// Every step responds the same way whether or not the email belongs to a real account (no
// SUCCESS/FAILURE tells an attacker which emails are registered) except step 3/4, which operate
// on a token that already proves the caller received a real email in step 2.
public interface IConsumerPasswordResetService
{
    Task RequestForgotPasswordOtpAsync(string email, CancellationToken cancellationToken = default);

    Task<PasswordResetOtpResult> VerifyForgotPasswordOtpAsync(string email, string otp, CancellationToken cancellationToken = default);

    Task<PasswordResetOtpResult> RequestPasswordResetConfirmationOtpAsync(string email, string token, CancellationToken cancellationToken = default);

    Task<PasswordResetOtpResult> ConfirmPasswordResetAsync(string email, string token, string otp, string newPassword, CancellationToken cancellationToken = default);
}
