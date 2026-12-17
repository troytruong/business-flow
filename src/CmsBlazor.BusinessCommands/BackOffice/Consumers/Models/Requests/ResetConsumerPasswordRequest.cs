using CmsBlazor.Core.Attributes.Validations;
namespace CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Requests;

public class ResetConsumerPasswordRequest
{
    // Hashed directly via IPasswordHasher (no UserManager, so none of Identity's own validators
    // run) -- the same policy as registration is enforced by the annotation.
    [PasswordPolicy]
    public string NewPassword { get; set; } = string.Empty;
}
