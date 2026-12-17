using CmsBlazor.BusinessCommands.BackOffice.Products.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.Validations.Queries;

// The product exists.
public class GetVariantsQueryValidationHandler : BaseCommandHandlerDataValidation<GetVariantsQuery, VariantPaginatedResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public GetVariantsQueryValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        GetVariantsQuery query)
        : base(query)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateProductExistsAsync))]
    private async Task<VariantPaginatedResponse> ValidateProductExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.ProductRepository.Query.AnyAsync(p => p.Id == _command.ProductId, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Product not found.", ProductQueryHandlerErrorCodes.NotFound);
}
