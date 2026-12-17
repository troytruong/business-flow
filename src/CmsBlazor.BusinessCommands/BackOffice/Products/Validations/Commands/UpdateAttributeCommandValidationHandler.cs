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
public class UpdateAttributeCommandValidationHandler : BaseCommandHandlerDataValidation<UpdateAttributeCommand, AttributeResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public UpdateAttributeCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        UpdateAttributeCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateExistsAsync))]
    private async Task<AttributeResponse> ValidateExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.AttributeRepository.Query.AnyAsync(a => a.Id == _command.Id, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Attribute not found.", ProductCommandHandlerErrorCodes.NotFound);
}
