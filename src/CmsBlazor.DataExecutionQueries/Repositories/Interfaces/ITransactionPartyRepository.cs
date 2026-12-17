using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.TransactionParty;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;

public interface ITransactionPartyRepository<TUserIdentity> : IBaseRepository<TransactionPartyEntity, ITransactionPartyExecution, TUserIdentity>
    where TUserIdentity : IdentityUser<Guid>
{
}
