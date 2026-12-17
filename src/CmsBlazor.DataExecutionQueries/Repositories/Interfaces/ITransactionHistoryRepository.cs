using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.TransactionHistory;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;

public interface ITransactionHistoryRepository<TUserIdentity> : IBaseRepository<TransactionHistoryEntity, ITransactionHistoryExecution, TUserIdentity>
    where TUserIdentity : IdentityUser<Guid>
{
}
