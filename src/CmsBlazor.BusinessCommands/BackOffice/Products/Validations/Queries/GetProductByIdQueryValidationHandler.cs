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
public class GetProductByIdQueryValidationHandler : BaseCommandHandlerDataValidation<GetProductByIdQuery, ProductResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public GetProductByIdQueryValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        GetProductByIdQuery query)
        : base(query)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateExistsAsync))]
    private async Task<ProductResponse> ValidateExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.ProductRepository.Query.AnyAsync(e => e.Id == _command.Id, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Product not found.", ProductQueryHandlerErrorCodes.NotFound);
}
