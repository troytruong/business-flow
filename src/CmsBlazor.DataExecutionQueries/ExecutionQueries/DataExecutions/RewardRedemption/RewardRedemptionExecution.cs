using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.DataExecutionQueries.ExecutionQueries.RewardRedemption;

public class RewardRedemptionExecution : BaseDataExecution<CmsDbContext, RewardRedemptionEntity>,
IRewardRedemptionExecution
{
    public RewardRedemptionExecution(
        IBaseIdentityContext security,
        CmsDbContext dbContext) : base(security, dbContext)
    {
    }
}
