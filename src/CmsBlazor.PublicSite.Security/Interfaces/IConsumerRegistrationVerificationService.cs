namespace CmsBlazor.PublicSite.Security.Interfaces;

public sealed record RegistrationOtpResult(bool Success, string Error);

public sealed record RegistrationOtpVerifyResult(bool Success, string Error, string VerificationToken);

// Verifies a consumer owns their email BEFORE PublicSiteAuthController.Register creates the
// account, front to back:
//   1. RequestRegistrationOtpAsync -- consumer submits the email they intend to register with;
//      if it's already registered, this fails outright (unlike forgot-password, there's no
//      enumeration concern here -- Register's own CreateAsync already reveals a duplicate email).
//      Otherwise an OTP is emailed.
//   2. VerifyRegistrationOtpAsync -- consumer submits that OTP; on success, an opaque
//      VerificationToken is returned (NOT typed in by the consumer -- it travels through
//      Register.razor's own component state straight into the final register call).
//   3. Register itself calls ConsumeRegistrationVerificationTokenAsync with that token before
//      creating the account -- a Register call with no valid, unexpired, unused token for that
//      email is rejected, so an account can never be created without having verified the email.
public interface IConsumerRegistrationVerificationService
{
    Task<RegistrationOtpResult> RequestRegistrationOtpAsync(string email, CancellationToken cancellationToken = default);

    Task<RegistrationOtpVerifyResult> VerifyRegistrationOtpAsync(string email, string otp, CancellationToken cancellationToken = default);

    Task<bool> ConsumeRegistrationVerificationTokenAsync(string email, string verificationToken, CancellationToken cancellationToken = default);
}
