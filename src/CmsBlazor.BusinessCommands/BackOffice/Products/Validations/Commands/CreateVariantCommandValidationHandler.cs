using CmsBlazor.BusinessCommands.BackOffice.Products.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Responses;
using CmsBlazor.BusinessCommands.Extensions;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.Validations.Commands;

// The product exists; the variant has a value for every product attribute and none else, valid prices,
// a code unique within the product, and values no sibling already has.
public class CreateVariantCommandValidationHandler : BaseCommandHandlerDataValidation<CreateVariantCommand, ProductResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public CreateVariantCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        CreateVariantCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateProductExistsAsync))]
    private async Task<ProductResponse> ValidateProductExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.ProductRepository.Query.AnyAsync(p => p.Id == _command.ProductId && !p.IsDeleted, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Product not found.", ProductCommandHandlerErrorCodes.NotFound);

    [CommandDataValidationMethod(2, nameof(ValidateValuesAndPricesAsync))]
    private async Task<ProductResponse> ValidateValuesAndPricesAsync(CancellationToken cancellationToken)
    {
        var attributeIds = await _unitOfWork.ProductAttributeRepository.Query
            .AsNoTracking()
            .Where(a => a.ProductId == _command.ProductId)
            .Select(a => a.AttributeId)
            .ToListAsync(cancellationToken);
        var productTypeId = await _unitOfWork.ProductRepository.Query
            .Where(p => p.Id == _command.ProductId)
            .Select(p => p.ProductTypeId)
            .FirstAsync(cancellationToken);

        var error = CatalogueRules.ValidateNewVariantValues(attributeIds, _command.Request.Values ?? [])
            ?? await _unitOfWork.ValidatePricesAsync(productTypeId, _command.Request.Prices ?? [], cancellationToken);
        return error == null ? Response.Ok() : Response.Fail(error, ProductCommandHandlerErrorCodes.ValidationFailed);
    }

    [CommandDataValidationMethod(3, nameof(ValidateCodeIsFreeAsync))]
    private async Task<ProductResponse> ValidateCodeIsFreeAsync(CancellationToken cancellationToken)
    {
        var code = _command.Request.Code.NormalizeCode();
        return await _unitOfWork.ProductVariantRepository.Query.AnyAsync(v => v.ProductId == _command.ProductId && v.Code == code, cancellationToken)
            ? Response.Fail($"This product already has a variant with code {code}.", ProductCommandHandlerErrorCodes.ValidationFailed)
            : Response.Ok();
    }

    [CommandDataValidationMethod(4, nameof(ValidateNotADuplicateAsync))]
    private async Task<ProductResponse> ValidateNotADuplicateAsync(CancellationToken cancellationToken)
    {
        var values = (_command.Request.Values ?? []).ToDictionary(v => v.AttributeId, v => v.Value);
        var siblings = await _unitOfWork.ProductVariantRepository.LoadValueMapsAsync(_command.ProductId, null, cancellationToken);
        return CatalogueRules.DuplicatesSibling(siblings, values)
            ? Response.Fail("Another variant already has exactly these attribute values.", ProductCommandHandlerErrorCodes.ValidationFailed)
            : Response.Ok();
    }
}
