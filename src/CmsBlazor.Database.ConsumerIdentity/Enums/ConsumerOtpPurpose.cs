using System.Text.Json.Serialization;

namespace CmsBlazor.Database.ConsumerIdentity.Enums;

// Forgot-password is a two-OTP flow: one to prove email ownership before a reset link is sent,
// and a second (independent) one to prove it again right before the new password is actually set
// -- see ConsumerPasswordResetService. Registration email verification is a similar two-step shape
// -- see ConsumerRegistrationVerificationService -- but the second "code" is an opaque verification
// token rather than something the consumer types in, since it travels machine-to-machine (WebUI
// component state -> the final register call) rather than through a human. All codes/tokens live
// in the same ConsumerOtpEntity table, distinguished by Purpose so one issued for one step/flow can
// never be replayed for another.
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ConsumerOtpPurpose
{
    ForgotPasswordRequest,
    PasswordResetConfirmation,
    RegistrationEmailOtp,
    RegistrationEmailVerified
}
