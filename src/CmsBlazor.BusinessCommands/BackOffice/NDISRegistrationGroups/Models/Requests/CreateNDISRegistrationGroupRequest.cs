using CmsBlazor.Core.Attributes.Validations;
namespace CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Requests;

public sealed class CreateNDISRegistrationGroupRequest
{
    [RequiredText]
    public string RegistrationGroupNumber { get; set; } = string.Empty;

    [RequiredText]
    public string RegistrationGroupName { get; set; } = string.Empty;
}
