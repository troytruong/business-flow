using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Extensions;
using CmsBlazor.Database.ConsumerIdentity.DbContexts;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.Security.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.PublicSite.Security;

public sealed class ConsumerIdentityContext : 
BaseIdentityContext<ConsumerIdentityDbContext, ConsumerIdentityEntity>, 
IIdentityContext<ConsumerIdentityEntity>
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public ConsumerIdentityContext(
        IHttpContextAccessor httpContextAccessor,
        UserManager<ConsumerIdentityEntity> userManager,
        ConsumerIdentityDbContext dbContext)
        : base(userManager, dbContext)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public ConsumerIdentityEntity CurrentUser => _currentUser ??= GetCurrentUser() ?? throw new InvalidOperationException("Current user is not available.");

    protected override ConsumerIdentityEntity GetCurrentUser()
    {
        return _userManager.GetCurrentUser(_httpContextAccessor) ?? throw new InvalidOperationException("Current user is not available.");
    }
}