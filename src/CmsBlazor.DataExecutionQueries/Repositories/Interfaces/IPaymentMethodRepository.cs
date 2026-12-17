using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.PaymentMethod;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;

public interface IPaymentMethodRepository<TUserIdentity> : IBaseRepository<PaymentMethodEntity, IPaymentMethodExecution, TUserIdentity>
    where TUserIdentity : IdentityUser<Guid>
{
}
