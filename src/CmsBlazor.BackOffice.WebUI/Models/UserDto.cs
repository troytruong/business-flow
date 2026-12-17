namespace CmsBlazor.BackOffice.WebUI.Models;

// Mirrors UserItemResult.
public sealed class UserDto
{
    public Guid Id { get; set; }
    public DateTime CreatedDate { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public bool IsDeleted { get; set; }
    public List<string> Roles { get; set; } = [];
}

public sealed class CreateUserRequestDto
{
    public string Email { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = [];
}
