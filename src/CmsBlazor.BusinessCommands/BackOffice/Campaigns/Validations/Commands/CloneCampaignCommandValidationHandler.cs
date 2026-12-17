using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Responses;
using CmsBlazor.BusinessCommands.Extensions;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.Validations.Commands;

// The campaign being copied exists -- any status -- and the clone's code is free.
public class CloneCampaignCommandValidationHandler : BaseCommandHandlerDataValidation<CloneCampaignCommand, CampaignResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public CloneCampaignCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        CloneCampaignCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateSourceExistsAsync))]
    private async Task<CampaignResponse> ValidateSourceExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.CampaignRepository.Query.AnyAsync(c => c.Id == _command.Id, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Campaign not found.", CampaignCommandHandlerErrorCodes.NotFound);

    // Codes are unique across every campaign, whatever its status.
    [CommandDataValidationMethod(2, nameof(ValidateCodeFreeAsync))]
    private async Task<CampaignResponse> ValidateCodeFreeAsync(CancellationToken cancellationToken)
    {
        var code = _command.Request.Code.NormalizeCode();
        return await _unitOfWork.CampaignRepository.Query.AnyAsync(c => c.Code == code, cancellationToken)
            ? Response.Fail($"A campaign with code {code} already exists.", CampaignCommandHandlerErrorCodes.ValidationFailed)
            : Response.Ok();
    }
}
