using CmsBlazor.BusinessCommands.BackOffice.Partners.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Partners.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Partners.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Partners.Validations.Commands;

// The partner must exist.
public class SetPartnerStatusCommandValidationHandler : BaseCommandHandlerDataValidation<SetPartnerStatusCommand, PartnerResponse>
{
    private readonly IBackOfficeUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public SetPartnerStatusCommandValidationHandler(
        IBackOfficeUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        SetPartnerStatusCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidatePartnerExistsAsync))]
    private async Task<PartnerResponse> ValidatePartnerExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.PartnerRepository.Query.AnyAsync(p => p.PartnerId == _command.PartnerId, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Partner not found.", PartnerCommandHandlerErrorCodes.NotFound);
}
