using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.Core.Extensions;
public static class UserManagerExtensions
{
    public static TIdentityUser GetCurrentUser<TIdentityUser>(
        this UserManager<TIdentityUser> userManager, 
    IHttpContextAccessor httpContextAccessor)
    where TIdentityUser : IdentityUser<Guid>
    {
        return GetCurrentUserAsync(userManager, httpContextAccessor)
        .ConfigureAwait(false)
        .GetAwaiter().GetResult()!;
    }

    public static async Task<TIdentityUser> GetCurrentUserAsync<TIdentityUser>(
        this UserManager<TIdentityUser> userManager, 
    IHttpContextAccessor httpContextAccessor)
    where TIdentityUser : IdentityUser<Guid>
    {
        var httpContext = httpContextAccessor.HttpContext;
        if (httpContext != null)
        {
            var user = httpContext.User;
            if (user != null)
            {
                var userId = userManager.GetUserId(user);
                if (!string.IsNullOrEmpty(userId))
                {
                    var applicationUser = await userManager.FindByIdAsync(userId);
                    if (applicationUser != null)
                    {
                        return applicationUser;
                    }
                }
            }
            
            return null;
        }
        throw new InvalidOperationException("Unable to retrieve the current user.");
    }
}