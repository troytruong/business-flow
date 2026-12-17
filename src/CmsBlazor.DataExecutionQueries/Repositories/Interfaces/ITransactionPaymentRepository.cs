using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.TransactionPayment;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;

public interface ITransactionPaymentRepository<TUserIdentity> : IBaseRepository<TransactionPaymentEntity, ITransactionPaymentExecution, TUserIdentity>
    where TUserIdentity : IdentityUser<Guid>
{
}
