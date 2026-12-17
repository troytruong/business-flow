using CmsBlazor.BusinessCommands.BackOffice.Campaigns.QueryExtensions;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.DataExecutionQueries.Repositories.Extensions;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.Cms.Constants;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.CommandHandlers;

// What every campaign command shares: it answers with the whole campaign it changed, read back
// fresh -- rules, conditions, reward events and totals (CampaignQueryExtensions.ToItemResultQueryable).
public abstract class CampaignCommandHandlerBase : BaseHandler<CampaignItemResult, CampaignResponse>
{
    protected readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    protected CampaignCommandHandlerBase(IServiceProvider serviceProvider, ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
    }

    // The campaign as the API returns it; empty when it doesn't exist.
    protected IQueryable<CampaignItemResult> CampaignItem(Guid campaignId)
        => _unitOfWork.CampaignRepository.Query
            .Where(c => c.Id == campaignId)
            .ToItemResultQueryable(
                _unitOfWork.RewardRedemptionRepository.Query,
                _unitOfWork.BudgetRepository.Query,
                _unitOfWork.VariantPriceRepository.OnSale(ProductCodes.Credit, null));
}
