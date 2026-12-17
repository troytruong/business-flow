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
public class CreateCurrencyCommandValidationHandler : BaseCommandHandlerDataValidation<CreateCurrencyCommand, CurrencyResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public CreateCurrencyCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        CreateCurrencyCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateCodeIsFreeAsync))]
    private async Task<CurrencyResponse> ValidateCodeIsFreeAsync(CancellationToken cancellationToken)
    {
        var code = _command.Request.Code.NormalizeCode();
        return await _unitOfWork.CurrencyRepository.Query.AnyAsync(c => c.Code == code, cancellationToken)
            ? Response.Fail($"A currency with code {code} already exists.", ProductCommandHandlerErrorCodes.ValidationFailed)
            : Response.Ok();
    }
}
