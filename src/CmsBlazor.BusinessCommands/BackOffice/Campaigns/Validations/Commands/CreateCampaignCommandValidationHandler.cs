using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.QueryExtensions;
using CmsBlazor.BusinessCommands.Extensions;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.Validations.Commands;

// Its code is free, and it pays in an active real currency.
public class CreateCampaignCommandValidationHandler : BaseCommandHandlerDataValidation<CreateCampaignCommand, CampaignResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public CreateCampaignCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        CreateCampaignCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    // Codes are unique across every campaign, whatever its status.
    [CommandDataValidationMethod(1, nameof(ValidateCodeFreeAsync))]
    private async Task<CampaignResponse> ValidateCodeFreeAsync(CancellationToken cancellationToken)
    {
        var code = _command.Request.Code.NormalizeCode();
        return await _unitOfWork.CampaignRepository.Query.AnyAsync(c => c.Code == code, cancellationToken)
            ? Response.Fail($"A campaign with code {code} already exists.", CampaignCommandHandlerErrorCodes.ValidationFailed)
            : Response.Ok();
    }

    // A campaign is paid from its funder's budget, which never holds credits.
    [CommandDataValidationMethod(2, nameof(ValidateCurrencyAsync))]
    private async Task<CampaignResponse> ValidateCurrencyAsync(CancellationToken cancellationToken)
    {
        var currencyCode = _command.Request.CurrencyCode.NormalizeCode();
        return await _unitOfWork.CurrencyRepository.Query.AsNoTracking().PayingCampaigns(currencyCode).AnyAsync(cancellationToken)
            ? Response.Ok()
            : Response.Fail($"{currencyCode} isn't an active real currency -- a campaign is paid from a budget, never in credits.", CampaignCommandHandlerErrorCodes.ValidationFailed);
    }
}
