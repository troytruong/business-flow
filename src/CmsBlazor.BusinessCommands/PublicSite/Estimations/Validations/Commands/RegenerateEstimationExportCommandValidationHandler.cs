using CmsBlazor.BusinessCommands.PublicSite.Estimations.Interfaces.Commands;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.Security.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.Validations.Commands;

// Owner-only -- unlike export/download, this changes state (resets the row, replaces the PDF). There
// has to be an export already, and none in progress.
public class RegenerateEstimationExportCommandValidationHandler : BaseCommandHandlerDataValidation<RegenerateEstimationExportCommand, EstimationExportResponse>
{
    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<ConsumerIdentityEntity> _identityContext;

    public RegenerateEstimationExportCommandValidationHandler(
        ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork,
        IIdentityContext<ConsumerIdentityEntity> identityContext,
        RegenerateEstimationExportCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
        _identityContext = identityContext;
    }

    // The caller's own estimation -- NotFound, not Forbidden, so another consumer's isn't confirmed to exist.
    [CommandDataValidationMethod(1, nameof(ValidateOwnedAsync))]
    private async Task<EstimationExportResponse> ValidateOwnedAsync(CancellationToken cancellationToken)
    {
        var consumerId = _identityContext.CurrentUser.Id;
        return await _unitOfWork.EstimationRepository.Query.AnyAsync(e => e.Id == _command.EstimationId && e.OwnerId == consumerId, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Estimation not found.", EstimationCommandHandlerErrorCodes.NotFound);
    }

    [CommandDataValidationMethod(2, nameof(ValidateExportAsync))]
    private async Task<EstimationExportResponse> ValidateExportAsync(CancellationToken cancellationToken)
    {
        var status = await _unitOfWork.EstimationExportRepository.Query
            .AsNoTracking()
            .Where(e => e.EstimationId == _command.EstimationId)
            .Select(e => (EstimationExportStatus?)e.Status)
            .FirstOrDefaultAsync(cancellationToken);
        return status == null ? Response.Fail("No export exists yet for this estimation.", EstimationCommandHandlerErrorCodes.ExportFailed)
            : status is EstimationExportStatus.Pending or EstimationExportStatus.Processing ? Response.Fail("An export is already in progress for this estimation.", EstimationCommandHandlerErrorCodes.ExportFailed)
            : Response.Ok();
    }
}
