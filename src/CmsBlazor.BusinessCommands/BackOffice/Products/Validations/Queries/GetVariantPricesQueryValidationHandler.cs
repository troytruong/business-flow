using CmsBlazor.BusinessCommands.BackOffice.Products.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.Validations.Queries;

// The variant exists, in that (live) product.
public class GetVariantPricesQueryValidationHandler : BaseCommandHandlerDataValidation<GetVariantPricesQuery, VariantPricePaginatedResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public GetVariantPricesQueryValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        GetVariantPricesQuery query)
        : base(query)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateVariantExistsAsync))]
    private async Task<VariantPricePaginatedResponse> ValidateVariantExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.ProductVariantRepository.Query.AnyAsync(
                v => v.Id == _command.VariantId && v.ProductId == _command.ProductId && !v.Product.IsDeleted, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Variant not found.", ProductQueryHandlerErrorCodes.NotFound);
}
