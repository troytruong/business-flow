using CmsBlazor.BusinessCommands.BackOffice.Budgets.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Budgets.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Budgets.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Budgets.QueryExtensions;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.Security.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Budgets.Validations.Commands;

// The caller's budget holds the currency, and no deposit into it is still open. (That it's empty is
// checked by the handler's conditional update, which removes it.)
public class RemoveBudgetCurrencyCommandValidationHandler : BaseCommandHandlerDataValidation<RemoveBudgetCurrencyCommand, BudgetResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<BackOfficeIdentityEntity> _identityContext;

    public RemoveBudgetCurrencyCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        IIdentityContext<BackOfficeIdentityEntity> identityContext,
        RemoveBudgetCurrencyCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
        _identityContext = identityContext;
    }

    [CommandDataValidationMethod(1, nameof(ValidateHeldAsync))]
    private async Task<BudgetResponse> ValidateHeldAsync(CancellationToken cancellationToken)
    {
        var currencyCode = (_command.CurrencyCode ?? string.Empty).Trim().ToUpperInvariant();
        var ownerId = _identityContext.CurrentUser.Id;
        return await _unitOfWork.BudgetRepository.Query
                .AnyAsync(b => b.OwnerId == ownerId && b.OwnerType == PartyType.BackOfficeUser && b.CurrencyCode == currencyCode, cancellationToken)
            ? Response.Ok()
            : Response.Fail($"Your budget doesn't hold {currencyCode}.", BudgetCommandHandlerErrorCodes.NotFound);
    }

    [CommandDataValidationMethod(2, nameof(ValidateNoOpenDepositAsync))]
    private async Task<BudgetResponse> ValidateNoOpenDepositAsync(CancellationToken cancellationToken)
    {
        var currencyCode = (_command.CurrencyCode ?? string.Empty).Trim().ToUpperInvariant();
        var ownerId = _identityContext.CurrentUser.Id;
        return await _unitOfWork.TransactionRepository.Query
                .OpenDepositsInto(ownerId)
                .AnyAsync(t => t.CurrencyCode == currencyCode, cancellationToken)
            ? Response.Fail(
                $"A deposit into your {currencyCode} balance is still open -- it has to be completed or cancelled first.",
                BudgetCommandHandlerErrorCodes.ValidationFailed)
            : Response.Ok();
    }
}
