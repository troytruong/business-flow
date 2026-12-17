using CmsBlazor.Core.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.Security.Interfaces;
public interface IIdentityContext<TUserIdentity> : IBaseIdentityContext
    where TUserIdentity : IdentityUser<Guid>
{
    TUserIdentity CurrentUser { get; }
}