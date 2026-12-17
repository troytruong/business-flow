namespace CmsBlazor.Core.Interfaces;
public interface IBaseIdentityContext
{
    Guid? CurrentUserId { get; }
}