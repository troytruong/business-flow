using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.Core.Abstracts;
public abstract class BaseIdentityContext<TDbContext, TUserIdentity>
    where TDbContext : DbContext
    where TUserIdentity : IdentityUser<Guid>
{
    protected readonly UserManager<TUserIdentity> _userManager;
    protected readonly TDbContext _dbContext;

    protected TUserIdentity _currentUser;

    protected BaseIdentityContext(
        UserManager<TUserIdentity> userManager,
        TDbContext dbContext)
    {
        _userManager = userManager;
        _dbContext = dbContext;
    }

    public Guid? CurrentUserId => _currentUser?.Id ?? null;

    protected abstract TUserIdentity GetCurrentUser();
}