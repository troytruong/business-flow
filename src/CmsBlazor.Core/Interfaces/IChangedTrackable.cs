namespace CmsBlazor.Core.Interfaces;

public interface IChangedTrackable
{
    Guid? LastChangedTrackingId { get; set; }
}
