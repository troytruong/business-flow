using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Security.Interfaces;
using CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.Campaign;

namespace CmsBlazor.DataExecutionQueries.Repositories.BackOffices;
public sealed class CampaignRepository :
BaseRepository<CampaignEntity, CampaignExecution, BackOfficeIdentityEntity>,
ICampaignRepository<BackOfficeIdentityEntity>
{
    public CampaignRepository(
        IServiceProvider serviceProvider,
        IIdentityContext<BackOfficeIdentityEntity> userIdentityContext,
        CmsDbContext dbContext
        )
        : base(serviceProvider, userIdentityContext, dbContext)
    {
    }

    // Moves a campaign to `to` -- only if it is still in `from` (or `orFrom`) -- and adds the
    // status-history row the engine matches events against; the caller saves. The move is a
    // conditional update, so of two concurrent ones only one succeeds: false for the loser (or a
    // campaign that was never in `from`). Call inside ExecuteInTransactionAsync.
    public async Task<bool> TryChangeStatusAsync(
        Guid campaignId,
        CampaignStatus from,
        CampaignStatus? orFrom,
        CampaignStatus to,
        DateTime changedAt,
        CancellationToken cancellationToken)
    {
        var moved = await _dataExecution.ExecuteUpdateAsync(
            c => c.Id == campaignId && (c.Status == from || c.Status == orFrom),
            s => s.SetProperty(c => c.Status, to),
            cancellationToken);
        if (moved == 0)
        {
            return false;
        }

        await _dataExecution.AddRelatedAsync(new CampaignStatusHistoryEntity
        {
            CampaignId = campaignId,
            Status = to,
            ChangedAt = changedAt
        });
        return true;
    }
}
