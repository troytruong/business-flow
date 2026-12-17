using CmsBlazor.BusinessCommands.BackOffice.Budgets.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Budgets.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Budgets.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Security.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Budgets.Validations.Queries;

// The budget's owner -- the caller when no owner is given -- is a live account.
public class GetBudgetQueryValidationHandler : BaseCommandHandlerDataValidation<GetBudgetQuery, BudgetResponse>
{
    private readonly IBackOfficeUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<BackOfficeIdentityEntity> _identityContext;

    public GetBudgetQueryValidationHandler(
        IBackOfficeUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        IIdentityContext<BackOfficeIdentityEntity> identityContext,
        GetBudgetQuery query)
        : base(query)
    {
        _unitOfWork = unitOfWork;
        _identityContext = identityContext;
    }

    [CommandDataValidationMethod(1, nameof(ValidateOwnerExistsAsync))]
    private async Task<BudgetResponse> ValidateOwnerExistsAsync(CancellationToken cancellationToken)
    {
        var ownerId = _command.OwnerId ?? _identityContext.CurrentUser.Id;
        return await _unitOfWork.BackOfficeUserRepository.Query.AnyAsync(u => u.Id == ownerId && !u.IsDeleted, cancellationToken)
            ? Response.Ok()
            : Response.Fail("User not found.", BudgetQueryHandlerErrorCodes.NotFound);
    }
}
