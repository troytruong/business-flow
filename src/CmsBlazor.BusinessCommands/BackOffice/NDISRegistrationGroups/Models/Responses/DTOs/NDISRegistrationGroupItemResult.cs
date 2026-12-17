using CmsBlazor.Core.Abstracts;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Responses.DTOs;

public sealed class NDISRegistrationGroupItemResult : BaseItemResult<NDISRegistrationGroupItemResult>
{
    public string RegistrationGroupNumber { get; set; } = string.Empty;
    public string RegistrationGroupName { get; set; } = string.Empty;
}
