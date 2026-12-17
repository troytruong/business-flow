using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.Validations.Queries;

// The support catalogue import exists.
public class GetNDISSupportCatalogueImportByIdQueryValidationHandler : BaseCommandHandlerDataValidation<GetNDISSupportCatalogueImportByIdQuery, NDISSupportCatalogueImportResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public GetNDISSupportCatalogueImportByIdQueryValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        GetNDISSupportCatalogueImportByIdQuery query)
        : base(query)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateExistsAsync))]
    private async Task<NDISSupportCatalogueImportResponse> ValidateExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.NDISSupportCatalogueImportRepository.Query.AnyAsync(e => e.Id == _command.Id, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Support catalogue import not found.", NDISSupportCatalogueImportQueryHandlerErrorCodes.NotFound);
}
