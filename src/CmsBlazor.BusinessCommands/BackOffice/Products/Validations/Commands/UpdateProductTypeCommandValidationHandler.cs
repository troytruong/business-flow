using CmsBlazor.BusinessCommands.BackOffice.Products.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.Validations.Commands;

// It exists; its unit changes only while it has no products, and only to an active one.
public class UpdateProductTypeCommandValidationHandler : BaseCommandHandlerDataValidation<UpdateProductTypeCommand, ProductTypeResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public UpdateProductTypeCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        UpdateProductTypeCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateExistsAsync))]
    private async Task<ProductTypeResponse> ValidateExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.ProductTypeRepository.Query.AnyAsync(t => t.Id == _command.Id, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Product type not found.", ProductCommandHandlerErrorCodes.NotFound);

    [CommandDataValidationMethod(2, nameof(ValidateUnitChangeAsync))]
    private async Task<ProductTypeResponse> ValidateUnitChangeAsync(CancellationToken cancellationToken)
    {
        var currentUnitId = await _unitOfWork.ProductTypeRepository.Query
            .Where(t => t.Id == _command.Id)
            .Select(t => t.UnitTypeId)
            .FirstAsync(cancellationToken);
        if (_command.Request.UnitTypeId == currentUnitId)
        {
            return Response.Ok();
        }

        if (await _unitOfWork.ProductRepository.Query.AnyAsync(p => p.ProductTypeId == _command.Id, cancellationToken))
        {
            return Response.Fail("The unit can't change once the product type has products.", ProductCommandHandlerErrorCodes.ValidationFailed);
        }

        return await _unitOfWork.UnitTypeRepository.Query.AnyAsync(u => u.Id == _command.Request.UnitTypeId && u.IsActive, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Choose an active unit type.", ProductCommandHandlerErrorCodes.ValidationFailed);
    }
}
