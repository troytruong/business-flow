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

// Its code is unique; its product type and attributes are active; its first variant's prices are valid in their currencies.
public class CreateProductCommandValidationHandler : BaseCommandHandlerDataValidation<CreateProductCommand, ProductResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public CreateProductCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        CreateProductCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateCodeIsFreeAsync))]
    private async Task<ProductResponse> ValidateCodeIsFreeAsync(CancellationToken cancellationToken)
    {
        var code = _command.Request.Code.NormalizeCode();
        return await _unitOfWork.ProductRepository.Query.AnyAsync(p => p.Code == code, cancellationToken)
            ? Response.Fail($"A product with code {code} already exists.", ProductCommandHandlerErrorCodes.ValidationFailed)
            : Response.Ok();
    }

    [CommandDataValidationMethod(2, nameof(ValidateProductTypeIsActiveAsync))]
    private async Task<ProductResponse> ValidateProductTypeIsActiveAsync(CancellationToken cancellationToken)
        => await _unitOfWork.ProductTypeRepository.Query.AnyAsync(t => t.Id == _command.Request.ProductTypeId && t.IsActive, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Choose an active product type.", ProductCommandHandlerErrorCodes.ValidationFailed);

    [CommandDataValidationMethod(3, nameof(ValidateAttributesAreActiveAsync))]
    private async Task<ProductResponse> ValidateAttributesAreActiveAsync(CancellationToken cancellationToken)
    {
        var attributeIds = _command.Request.AttributeIds ?? [];
        var active = await _unitOfWork.AttributeRepository.Query.CountAsync(a => attributeIds.Contains(a.Id) && a.IsActive, cancellationToken);
        return active == attributeIds.Count
            ? Response.Ok()
            : Response.Fail("Only active attributes can be assigned.", ProductCommandHandlerErrorCodes.ValidationFailed);
    }

    [CommandDataValidationMethod(4, nameof(ValidatePricesAsync))]
    private async Task<ProductResponse> ValidatePricesAsync(CancellationToken cancellationToken)
        => await _unitOfWork.ValidatePricesAsync(_command.Request.ProductTypeId, _command.Request.Variant.Prices ?? [], cancellationToken) is { } error
            ? Response.Fail(error, ProductCommandHandlerErrorCodes.ValidationFailed)
            : Response.Ok();
}
