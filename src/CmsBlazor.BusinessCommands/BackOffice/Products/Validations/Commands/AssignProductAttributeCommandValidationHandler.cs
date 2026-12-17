using CmsBlazor.BusinessCommands.BackOffice.Products.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.Validations.Commands;

// The product exists, the attribute is active, and the product doesn't have it yet.
public class AssignProductAttributeCommandValidationHandler : BaseCommandHandlerDataValidation<AssignProductAttributeCommand, ProductResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public AssignProductAttributeCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        AssignProductAttributeCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateExistsAsync))]
    private async Task<ProductResponse> ValidateExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.ProductRepository.Query.AnyAsync(p => p.Id == _command.ProductId && !p.IsDeleted, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Product not found.", ProductCommandHandlerErrorCodes.NotFound);

    [CommandDataValidationMethod(2, nameof(ValidateAttributeIsActiveAsync))]
    private async Task<ProductResponse> ValidateAttributeIsActiveAsync(CancellationToken cancellationToken)
        => await _unitOfWork.AttributeRepository.Query.AnyAsync(a => a.Id == _command.Request.AttributeId && a.IsActive, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Only active attributes can be assigned.", ProductCommandHandlerErrorCodes.ValidationFailed);

    [CommandDataValidationMethod(3, nameof(ValidateNotAssignedYetAsync))]
    private async Task<ProductResponse> ValidateNotAssignedYetAsync(CancellationToken cancellationToken)
        => await _unitOfWork.ProductAttributeRepository.Query
                .AnyAsync(a => a.ProductId == _command.ProductId && a.AttributeId == _command.Request.AttributeId, cancellationToken)
            ? Response.Fail("The product already has this attribute.", ProductCommandHandlerErrorCodes.ValidationFailed)
            : Response.Ok();
}
