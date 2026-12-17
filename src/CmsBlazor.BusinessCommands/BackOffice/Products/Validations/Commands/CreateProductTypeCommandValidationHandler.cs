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

// Its code is unique, and its unit type is active.
public class CreateProductTypeCommandValidationHandler : BaseCommandHandlerDataValidation<CreateProductTypeCommand, ProductTypeResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public CreateProductTypeCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        CreateProductTypeCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateCodeIsFreeAsync))]
    private async Task<ProductTypeResponse> ValidateCodeIsFreeAsync(CancellationToken cancellationToken)
    {
        var code = _command.Request.Code.NormalizeCode();
        return await _unitOfWork.ProductTypeRepository.Query.AnyAsync(t => t.Code == code, cancellationToken)
            ? Response.Fail($"A product type with code {code} already exists.", ProductCommandHandlerErrorCodes.ValidationFailed)
            : Response.Ok();
    }

    [CommandDataValidationMethod(2, nameof(ValidateUnitTypeIsActiveAsync))]
    private async Task<ProductTypeResponse> ValidateUnitTypeIsActiveAsync(CancellationToken cancellationToken)
        => await _unitOfWork.UnitTypeRepository.Query.AnyAsync(u => u.Id == _command.Request.UnitTypeId && u.IsActive, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Choose an active unit type.", ProductCommandHandlerErrorCodes.ValidationFailed);
}
