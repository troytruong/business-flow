using CmsBlazor.Core.Attributes.Validations;
namespace CmsBlazor.BusinessCommands.BackOffice.Users.Models.Requests;

public class UpdateUserRequest
{
    [RequiredText]
    public string FullName { get; set; } = string.Empty;

    [RequiredText]
    public string Email { get; set; } = string.Empty;
}
