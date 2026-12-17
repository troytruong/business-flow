using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.QueryExtensions;
using CmsBlazor.BusinessCommands.Extensions;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Enums;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.Validations.Commands;

// It exists and isn't Ended. A Draft may move to any active real currency; once it has been activated
// its currency and start are locked and its end must be in the future. A limit never goes below what's
// already issued (a CHECK backs that up against the engine issuing meanwhile -- see the handler).
public class UpdateCampaignCommandValidationHandler : BaseCommandHandlerDataValidation<UpdateCampaignCommand, CampaignResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public UpdateCampaignCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        UpdateCampaignCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateChangeAsync))]
    private async Task<CampaignResponse> ValidateChangeAsync(CancellationToken cancellationToken)
    {
        var campaign = await _unitOfWork.CampaignRepository.Query
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == _command.Id, cancellationToken);
        if (campaign == null)
        {
            return Response.Fail("Campaign not found.", CampaignCommandHandlerErrorCodes.NotFound);
        }

        if (campaign.Status == CampaignStatus.Ended)
        {
            return Response.Fail("An ended campaign doesn't change.", CampaignCommandHandlerErrorCodes.ValidationFailed);
        }

        var request = _command.Request;
        var currencyCode = request.CurrencyCode.NormalizeCode();
        if (campaign.Status == CampaignStatus.Draft)
        {
            if (currencyCode != campaign.CurrencyCode
                && !await _unitOfWork.CurrencyRepository.Query.AsNoTracking().PayingCampaigns(currencyCode).AnyAsync(cancellationToken))
            {
                return Response.Fail($"{currencyCode} isn't an active real currency -- a campaign is paid from a budget, never in credits.", CampaignCommandHandlerErrorCodes.ValidationFailed);
            }
        }
        else
        {
            if (currencyCode != campaign.CurrencyCode || Math.Abs((request.StartsAt.AsUtc() - campaign.StartsAt).TotalSeconds) >= 1)
            {
                return Response.Fail(
                    "Once a campaign has been activated its currency and start are locked -- clone it to change them.",
                    CampaignCommandHandlerErrorCodes.ValidationFailed);
            }

            if (request.EndsAt?.AsUtc() is { } ends && ends <= DateTime.UtcNow)
            {
                return Response.Fail("A running campaign's end must be in the future -- end it instead.", CampaignCommandHandlerErrorCodes.ValidationFailed);
            }
        }

        return request.MaxRedemptions is { } max && max < campaign.IssuedRedemptions
            ? Response.Fail(
                $"{campaign.IssuedRedemptions} redemptions have already been issued -- the limit can't go below that.",
                CampaignCommandHandlerErrorCodes.ValidationFailed)
            : Response.Ok();
    }
}
