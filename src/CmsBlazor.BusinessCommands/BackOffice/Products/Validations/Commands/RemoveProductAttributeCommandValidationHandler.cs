using CmsBlazor.BusinessCommands.BackOffice.Products.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.Validations.Commands;

// The product has the attribute, and no variant still has a value for it.
public class RemoveProductAttributeCommandValidationHandler : BaseCommandHandlerDataValidation<RemoveProductAttributeCommand, ProductResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public RemoveProductAttributeCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        RemoveProductAttributeCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateAssignedAsync))]
    private async Task<ProductResponse> ValidateAssignedAsync(CancellationToken cancellationToken)
        => await _unitOfWork.ProductAttributeRepository.Query.AnyAsync(a => a.ProductId == _command.ProductId && a.AttributeId == _command.AttributeId && !a.Product.IsDeleted, cancellationToken)
            ? Response.Ok()
            : Response.Fail("The product doesn't have this attribute.", ProductCommandHandlerErrorCodes.NotFound);

    [CommandDataValidationMethod(2, nameof(ValidateNoValuesLeftAsync))]
    private async Task<ProductResponse> ValidateNoValuesLeftAsync(CancellationToken cancellationToken)
        => await _unitOfWork.VariantAttributeValueRepository.Query
                .AnyAsync(v => v.ProductId == _command.ProductId && v.AttributeId == _command.AttributeId, cancellationToken)
            ? Response.Fail("Some variants still have a value for this attribute. Clear those values first.", ProductCommandHandlerErrorCodes.ValidationFailed)
            : Response.Ok();
}
