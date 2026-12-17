using CmsBlazor.BusinessCommands.BackOffice.Products.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.Validations.Queries;

// The attribute exists.
public class GetAttributeByIdQueryValidationHandler : BaseCommandHandlerDataValidation<GetAttributeByIdQuery, AttributeResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public GetAttributeByIdQueryValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        GetAttributeByIdQuery query)
        : base(query)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateExistsAsync))]
    private async Task<AttributeResponse> ValidateExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.AttributeRepository.Query.AnyAsync(e => e.Id == _command.Id, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Attribute not found.", ProductQueryHandlerErrorCodes.NotFound);
}
