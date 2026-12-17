using CmsBlazor.BusinessCommands.BackOffice.Products.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.Validations.Queries;

// The unit type exists.
public class GetUnitTypeByIdQueryValidationHandler : BaseCommandHandlerDataValidation<GetUnitTypeByIdQuery, UnitTypeResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public GetUnitTypeByIdQueryValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        GetUnitTypeByIdQuery query)
        : base(query)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateExistsAsync))]
    private async Task<UnitTypeResponse> ValidateExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.UnitTypeRepository.Query.AnyAsync(e => e.Id == _command.Id, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Unit type not found.", ProductQueryHandlerErrorCodes.NotFound);
}
