using CmsBlazor.Core.Attributes.Validations;
namespace CmsBlazor.BusinessCommands.BackOffice.Users.Models.Requests;

public class AssignRoleRequest
{
    [RequiredText]
    public string Role { get; set; } = string.Empty;
}
