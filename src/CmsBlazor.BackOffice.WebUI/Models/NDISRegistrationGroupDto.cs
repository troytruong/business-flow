namespace CmsBlazor.BackOffice.WebUI.Models;

// Mirrors NDISRegistrationGroupItemResult.
public sealed class NDISRegistrationGroupDto
{
    public Guid Id { get; set; }
    public string RegistrationGroupNumber { get; set; } = string.Empty;
    public string RegistrationGroupName { get; set; } = string.Empty;
}
