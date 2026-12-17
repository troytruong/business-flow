using CmsBlazor.BusinessCommands.BackOffice.Products.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.Validations.Commands;

// The variant exists, and the price is valid in its currency.
public class SetVariantPriceCommandValidationHandler : BaseCommandHandlerDataValidation<SetVariantPriceCommand, ProductResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public SetVariantPriceCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        SetVariantPriceCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateExistsAsync))]
    private async Task<ProductResponse> ValidateExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.ProductVariantRepository.Query.AnyAsync(v => v.Id == _command.VariantId && v.ProductId == _command.ProductId && !v.Product.IsDeleted, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Variant not found.", ProductCommandHandlerErrorCodes.NotFound);

    [CommandDataValidationMethod(2, nameof(ValidatePriceAsync))]
    private async Task<ProductResponse> ValidatePriceAsync(CancellationToken cancellationToken)
    {
        var productTypeId = await _unitOfWork.ProductVariantRepository.Query
            .Where(v => v.Id == _command.VariantId)
            .Select(v => v.Product.ProductTypeId)
            .FirstAsync(cancellationToken);
        return await _unitOfWork.ValidatePriceAsync(productTypeId, _command.Request.CurrencyId, _command.Request.Amount, cancellationToken) is { } error
            ? Response.Fail(error, ProductCommandHandlerErrorCodes.ValidationFailed)
            : Response.Ok();
    }
}
