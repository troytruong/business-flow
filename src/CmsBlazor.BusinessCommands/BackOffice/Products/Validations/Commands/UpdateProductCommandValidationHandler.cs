using CmsBlazor.BusinessCommands.BackOffice.Products.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.Validations.Commands;

// It exists.
public class UpdateProductCommandValidationHandler : BaseCommandHandlerDataValidation<UpdateProductCommand, ProductResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public UpdateProductCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        UpdateProductCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateExistsAsync))]
    private async Task<ProductResponse> ValidateExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.ProductRepository.Query.AnyAsync(p => p.Id == _command.Id && !p.IsDeleted, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Product not found.", ProductCommandHandlerErrorCodes.NotFound);
}
