using CmsBlazor.BusinessCommands.BackOffice.Partners.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Partners.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Partners.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Partners.Validations.Queries;

// The partner exists.
public class GetPartnerByPartnerIdQueryValidationHandler : BaseCommandHandlerDataValidation<GetPartnerByPartnerIdQuery, PartnerResponse>
{
    private readonly IBackOfficeUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public GetPartnerByPartnerIdQueryValidationHandler(
        IBackOfficeUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        GetPartnerByPartnerIdQuery query)
        : base(query)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidatePartnerExistsAsync))]
    private async Task<PartnerResponse> ValidatePartnerExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.PartnerRepository.Query.AnyAsync(p => p.PartnerId == _command.PartnerId, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Partner not found.", PartnerCommandHandlerErrorCodes.NotFound);
}
