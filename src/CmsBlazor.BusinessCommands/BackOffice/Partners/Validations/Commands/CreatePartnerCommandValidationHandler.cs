using CmsBlazor.BusinessCommands.BackOffice.Partners.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Partners.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Partners.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Partners.Validations.Commands;

// A partner id is unique.
public class CreatePartnerCommandValidationHandler : BaseCommandHandlerDataValidation<CreatePartnerCommand, PartnerCredentialResponse>
{
    private readonly IBackOfficeUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public CreatePartnerCommandValidationHandler(
        IBackOfficeUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        CreatePartnerCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidatePartnerIdIsFreeAsync))]
    private async Task<PartnerCredentialResponse> ValidatePartnerIdIsFreeAsync(CancellationToken cancellationToken)
        => await _unitOfWork.PartnerRepository.Query.AnyAsync(p => p.PartnerId == _command.Request.PartnerId, cancellationToken)
            ? Response.Fail("A partner with this PartnerId already exists.", PartnerCommandHandlerErrorCodes.CreationFailed)
            : Response.Ok();
}
