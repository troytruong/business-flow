using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Extensions;
using CmsBlazor.Database.BackOfficeIdentity.DbContexts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Security.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.BackOffice.Security;

public sealed class BackOfficeIdentityContext : 
BaseIdentityContext<BackOfficeIdentityDbContext, BackOfficeIdentityEntity>, 
IIdentityContext<BackOfficeIdentityEntity>
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public BackOfficeIdentityContext(
        IHttpContextAccessor httpContextAccessor,
        UserManager<BackOfficeIdentityEntity> userManager,
        BackOfficeIdentityDbContext dbContext)
        : base(userManager, dbContext)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public BackOfficeIdentityEntity CurrentUser => _currentUser ??= GetCurrentUser() ?? throw new InvalidOperationException("Current user is not available.");

    protected override BackOfficeIdentityEntity GetCurrentUser()
    {
        return _userManager.GetCurrentUser(_httpContextAccessor) ?? throw new InvalidOperationException("Current user is not available.");
    }
}