namespace CmsBlazor.Core.Interfaces;

public interface IEntityIdentifier : IAuditable
{
    Guid Id { get; set; }
}
