using CmsBlazor.Core.Attributes.Validations;
namespace CmsBlazor.BusinessCommands.BackOffice.Users.Models.Requests;

public class CreateUserRequest
{
    [RequiredText]
    public string Email { get; set; } = string.Empty;

    [RequiredText]
    public string UserName { get; set; } = string.Empty;

    [RequiredText]
    public string FullName { get; set; } = string.Empty;

    [RequiredText]
    public string Password { get; set; } = string.Empty;

    public IList<string> Roles { get; set; } = new List<string>();
}
