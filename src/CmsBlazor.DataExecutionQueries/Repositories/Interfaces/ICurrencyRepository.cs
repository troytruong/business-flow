using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.Currency;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;

public interface ICurrencyRepository<TUserIdentity> : IBaseRepository<CurrencyEntity, ICurrencyExecution, TUserIdentity>
    where TUserIdentity : IdentityUser<Guid>
{
}
