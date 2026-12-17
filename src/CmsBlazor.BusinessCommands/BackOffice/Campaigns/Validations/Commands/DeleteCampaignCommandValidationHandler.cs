using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Enums;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.Validations.Commands;

// It exists and is still a Draft -- anything that has been Active is history: end it instead.
public class DeleteCampaignCommandValidationHandler : BaseCommandHandlerDataValidation<DeleteCampaignCommand, CampaignResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public DeleteCampaignCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        DeleteCampaignCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateDraftAsync))]
    private async Task<CampaignResponse> ValidateDraftAsync(CancellationToken cancellationToken)
    {
        var status = await _unitOfWork.CampaignRepository.Query
            .AsNoTracking()
            .Where(c => c.Id == _command.Id)
            .Select(c => (CampaignStatus?)c.Status)
            .FirstOrDefaultAsync(cancellationToken);
        return status == null ? Response.Fail("Campaign not found.", CampaignCommandHandlerErrorCodes.NotFound)
            : status != CampaignStatus.Draft ? Response.Fail("Only a Draft can be deleted -- end the campaign instead.", CampaignCommandHandlerErrorCodes.ValidationFailed)
            : Response.Ok();
    }
}
