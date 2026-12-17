namespace CmsBlazor.Core.Interfaces;

public interface IAuditable
{
    DateTime CreatedDate { get; set; }
    Guid? CreatedBy { get; set; }
    DateTime? ModifiedDate { get; set; }
    Guid? ModifiedBy { get; set; }
}
