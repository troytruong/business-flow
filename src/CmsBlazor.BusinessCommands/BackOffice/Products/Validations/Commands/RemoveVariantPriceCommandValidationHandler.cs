using CmsBlazor.BusinessCommands.BackOffice.Products.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.Validations.Commands;

// The variant has a current price in that currency.
public class RemoveVariantPriceCommandValidationHandler : BaseCommandHandlerDataValidation<RemoveVariantPriceCommand, ProductResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public RemoveVariantPriceCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        RemoveVariantPriceCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateCurrentPriceExistsAsync))]
    private async Task<ProductResponse> ValidateCurrentPriceExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.VariantPriceRepository.Query.AnyAsync(p => p.VariantId == _command.VariantId
                && p.Variant.ProductId == _command.ProductId
                && !p.Variant.Product.IsDeleted
                && p.CurrencyId == _command.CurrencyId
                && p.EffectiveTo == null, cancellationToken)
            ? Response.Ok()
            : Response.Fail("The variant has no current price in that currency.", ProductCommandHandlerErrorCodes.NotFound);
}
