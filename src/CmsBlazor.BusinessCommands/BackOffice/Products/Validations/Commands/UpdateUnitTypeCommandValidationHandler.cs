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
public class UpdateUnitTypeCommandValidationHandler : BaseCommandHandlerDataValidation<UpdateUnitTypeCommand, UnitTypeResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public UpdateUnitTypeCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        UpdateUnitTypeCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateExistsAsync))]
    private async Task<UnitTypeResponse> ValidateExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.UnitTypeRepository.Query.AnyAsync(u => u.Id == _command.Id, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Unit type not found.", ProductCommandHandlerErrorCodes.NotFound);
}
