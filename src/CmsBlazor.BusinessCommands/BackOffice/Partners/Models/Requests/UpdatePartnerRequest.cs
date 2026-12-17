using CmsBlazor.Core.Attributes.Validations;
namespace CmsBlazor.BusinessCommands.BackOffice.Partners.Models.Requests;

// Updates display/authorization metadata only. Credentials are rotated via
// RotatePartnerSecretCommand; activation is toggled via SetPartnerStatusCommand.
public class UpdatePartnerRequest
{
    [RequiredText]
    public string Name { get; set; } = string.Empty;

    // Space-delimited list of scopes this partner is allowed to request.
    public string Scopes { get; set; } = string.Empty;
}
