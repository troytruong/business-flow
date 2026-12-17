using CmsBlazor.Core.Attributes.Validations;
namespace CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Requests;

public class UpdateConsumerRequest
{
    [RequiredText]
    public string FullName { get; set; } = string.Empty;

    [RequiredText]
    public string Email { get; set; } = string.Empty;
}
