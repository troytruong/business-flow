using CmsBlazor.BusinessCommands.BackOffice.Products.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.Validations.Commands;

// The variant exists and stays the default if it is one; its values are for the product's own attributes,
// and no sibling ends up with the same values.
public class UpdateVariantCommandValidationHandler : BaseCommandHandlerDataValidation<UpdateVariantCommand, ProductResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public UpdateVariantCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        UpdateVariantCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateExistsAsync))]
    private async Task<ProductResponse> ValidateExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.ProductVariantRepository.Query.AnyAsync(v => v.Id == _command.VariantId && v.ProductId == _command.ProductId && !v.Product.IsDeleted, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Variant not found.", ProductCommandHandlerErrorCodes.NotFound);

    [CommandDataValidationMethod(2, nameof(ValidateDefaultStaysAsync))]
    private async Task<ProductResponse> ValidateDefaultStaysAsync(CancellationToken cancellationToken)
        => await _unitOfWork.ProductVariantRepository.Query.AnyAsync(v => v.Id == _command.VariantId && v.IsDefault, cancellationToken)
                && !_command.Request.IsDefault
            ? Response.Fail("A product always has a default variant. Make another variant the default instead.", ProductCommandHandlerErrorCodes.ValidationFailed)
            : Response.Ok();

    [CommandDataValidationMethod(3, nameof(ValidateValuesAsync))]
    private async Task<ProductResponse> ValidateValuesAsync(CancellationToken cancellationToken)
    {
        var attributeIds = await _unitOfWork.ProductAttributeRepository.Query
            .AsNoTracking()
            .Where(a => a.ProductId == _command.ProductId)
            .Select(a => a.AttributeId)
            .ToListAsync(cancellationToken);
        return CatalogueRules.ValidateUpdatedVariantValues(attributeIds, _command.Request.Values ?? []) is { } error
            ? Response.Fail(error, ProductCommandHandlerErrorCodes.ValidationFailed)
            : Response.Ok();
    }

    // What the variant's values will be once this applies, compared against its siblings.
    [CommandDataValidationMethod(4, nameof(ValidateNotADuplicateAsync))]
    private async Task<ProductResponse> ValidateNotADuplicateAsync(CancellationToken cancellationToken)
    {
        var resulting = await _unitOfWork.VariantAttributeValueRepository.Query
            .AsNoTracking()
            .Where(v => v.VariantId == _command.VariantId)
            .ToDictionaryAsync(v => v.AttributeId, v => v.Value, cancellationToken);
        foreach (var value in _command.Request.Values ?? [])
        {
            if (string.IsNullOrWhiteSpace(value.Value))
            {
                resulting.Remove(value.AttributeId);
            }
            else
            {
                resulting[value.AttributeId] = value.Value.Trim();
            }
        }

        var siblings = await _unitOfWork.ProductVariantRepository.LoadValueMapsAsync(_command.ProductId, _command.VariantId, cancellationToken);
        return CatalogueRules.DuplicatesSibling(siblings, resulting)
            ? Response.Fail("Another variant already has exactly these attribute values.", ProductCommandHandlerErrorCodes.ValidationFailed)
            : Response.Ok();
    }
}
