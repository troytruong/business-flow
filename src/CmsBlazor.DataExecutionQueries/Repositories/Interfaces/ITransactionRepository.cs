using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.Transaction;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;

public interface ITransactionRepository<TUserIdentity> : IBaseRepository<TransactionEntity, ITransactionExecution, TUserIdentity>
    where TUserIdentity : IdentityUser<Guid>
{
}
