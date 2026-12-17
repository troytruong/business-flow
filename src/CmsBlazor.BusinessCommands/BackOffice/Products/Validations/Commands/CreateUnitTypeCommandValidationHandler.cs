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

// Its code is unique.
public class CreateUnitTypeCommandValidationHandler : BaseCommandHandlerDataValidation<CreateUnitTypeCommand, UnitTypeResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public CreateUnitTypeCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        CreateUnitTypeCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateCodeIsFreeAsync))]
    private async Task<UnitTypeResponse> ValidateCodeIsFreeAsync(CancellationToken cancellationToken)
    {
        var code = _command.Request.Code.NormalizeCode();
        return await _unitOfWork.UnitTypeRepository.Query.AnyAsync(u => u.Code == code, cancellationToken)
            ? Response.Fail($"A unit type with code {code} already exists.", ProductCommandHandlerErrorCodes.ValidationFailed)
            : Response.Ok();
    }
}
