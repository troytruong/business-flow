using CmsBlazor.Core.Attributes.Validations;
namespace CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Requests;

public class CreateConsumerRequest
{
    [RequiredText]
    public string Email { get; set; } = string.Empty;

    [RequiredText]
    public string UserName { get; set; } = string.Empty;

    [RequiredText]
    public string FullName { get; set; } = string.Empty;

    [RequiredText]
    public string Password { get; set; } = string.Empty;
}
