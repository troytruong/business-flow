using CmsBlazor.Core.Attributes.Validations;
namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Requests;

public sealed class ShareConsumerToEstimationRequest
{
    [RequiredText]
    public string ConsumerEmail { get; set; } = string.Empty;
}
