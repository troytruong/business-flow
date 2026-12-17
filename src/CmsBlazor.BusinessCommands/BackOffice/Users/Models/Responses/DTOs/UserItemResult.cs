using CmsBlazor.Core.Abstracts;

namespace CmsBlazor.BusinessCommands.BackOffice.Users.Models.Responses.DTOs;

public sealed class UserItemResult : BaseItemResult<UserItemResult>
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public bool IsDeleted { get; set; }
    public IList<string> Roles { get; set; } = new List<string>();
}
