using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.Repositories.Extensions;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Constants;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.Security.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.Validations.Commands;

// The campaign is in a status the action moves from (CampaignStatusTransitions). Activating or
// resuming commits a budget, so it is the FUNDER's alone, and only once the campaign is ready to run:
// rules that each reward something (activate), an end still ahead, the Credit product on sale in its
// currency, and the funder's budget holding that currency.
public class ChangeCampaignStatusCommandValidationHandler : BaseCommandHandlerDataValidation<ChangeCampaignStatusCommand, CampaignResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<BackOfficeIdentityEntity> _identityContext;

    public ChangeCampaignStatusCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        IIdentityContext<BackOfficeIdentityEntity> identityContext,
        ChangeCampaignStatusCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
        _identityContext = identityContext;
    }

    [CommandDataValidationMethod(1, nameof(ValidateFromStatusAsync))]
    private async Task<CampaignResponse> ValidateFromStatusAsync(CancellationToken cancellationToken)
    {
        var status = await _unitOfWork.CampaignRepository.Query
            .AsNoTracking()
            .Where(c => c.Id == _command.Id)
            .Select(c => (CampaignStatus?)c.Status)
            .FirstOrDefaultAsync(cancellationToken);
        if (status == null)
        {
            return Response.Fail("Campaign not found.", CampaignCommandHandlerErrorCodes.NotFound);
        }

        var (from, orFrom, _) = CampaignStatusTransitions.Of(_command.Action);
        return status == from || status == orFrom
            ? Response.Ok()
            : Response.Fail(
                $"The campaign is {status}, so it can't be {CampaignStatusTransitions.Verb(_command.Action)}.",
                CampaignCommandHandlerErrorCodes.ValidationFailed);
    }

    // Pausing and ending are any admin's -- stopping spending is always safe.
    [CommandDataValidationMethod(2, nameof(ValidateFunderAsync))]
    private async Task<CampaignResponse> ValidateFunderAsync(CancellationToken cancellationToken)
    {
        if (_command.Action is not (CampaignStatusAction.Activate or CampaignStatusAction.Resume))
        {
            return Response.Ok();
        }

        var funder = await _unitOfWork.CampaignRepository.Query
            .AsNoTracking()
            .Where(c => c.Id == _command.Id)
            .Select(c => new { c.FunderId, c.FunderFullName })
            .FirstAsync(cancellationToken);
        return funder.FunderId == _identityContext.CurrentUser.Id
            ? Response.Ok()
            : Response.Fail(
                $"Only the campaign's funder ({funder.FunderFullName}) can {(_command.Action == CampaignStatusAction.Activate ? "activate" : "resume")} it -- it pays from their budget.",
                CampaignCommandHandlerErrorCodes.Forbidden);
    }

    [CommandDataValidationMethod(3, nameof(ValidateReadyToRunAsync))]
    private async Task<CampaignResponse> ValidateReadyToRunAsync(CancellationToken cancellationToken)
    {
        if (_command.Action is not (CampaignStatusAction.Activate or CampaignStatusAction.Resume))
        {
            return Response.Ok();
        }

        var campaign = await _unitOfWork.CampaignRepository.Query
            .AsNoTracking()
            .Include(c => c.Rules).ThenInclude(r => r.RewardEvents)
            .FirstAsync(c => c.Id == _command.Id, cancellationToken);
        if (_command.Action == CampaignStatusAction.Activate)
        {
            if (campaign.Rules.Count == 0)
            {
                return Response.Fail("Add at least one rule before activating the campaign.", CampaignCommandHandlerErrorCodes.ValidationFailed);
            }

            if (campaign.Rules.FirstOrDefault(r => r.RewardEvents.Count == 0) is { } empty)
            {
                return Response.Fail($"Rule \"{empty.Name}\" has no reward event.", CampaignCommandHandlerErrorCodes.ValidationFailed);
            }
        }

        if (campaign.EndsAt is { } endsAt && endsAt <= DateTime.UtcNow)
        {
            return Response.Fail("The campaign's end has already passed -- move it later first.", CampaignCommandHandlerErrorCodes.ValidationFailed);
        }

        var sellable = await _unitOfWork.VariantPriceRepository.FindSellableAsync(ProductCodes.Credit, null, campaign.CurrencyCode, cancellationToken);
        if (sellable is not { CurrencyIsInternal: false })
        {
            return Response.Fail($"Credits aren't on sale in {campaign.CurrencyCode} -- price the Credit product in it first.", CampaignCommandHandlerErrorCodes.ValidationFailed);
        }

        var holdsCurrency = await _unitOfWork.BudgetRepository.Query
            .AsNoTracking()
            .AnyAsync(b => b.OwnerId == campaign.FunderId
                && b.OwnerType == PartyType.BackOfficeUser
                && b.CurrencyCode == campaign.CurrencyCode, cancellationToken);
        return holdsCurrency
            ? Response.Ok()
            : Response.Fail($"Your budget doesn't hold {campaign.CurrencyCode} -- add it on My Budget first.", CampaignCommandHandlerErrorCodes.ValidationFailed);
    }
}
