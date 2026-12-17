using CmsBlazor.BusinessCommands.BackOffice.Budgets.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Budgets.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Budgets.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.Security.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Budgets.Validations.Commands;

// The currency exists, is a real one, is active -- and the caller's budget doesn't hold it yet.
public class AddBudgetCurrencyCommandValidationHandler : BaseCommandHandlerDataValidation<AddBudgetCurrencyCommand, BudgetResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<BackOfficeIdentityEntity> _identityContext;

    public AddBudgetCurrencyCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        IIdentityContext<BackOfficeIdentityEntity> identityContext,
        AddBudgetCurrencyCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
        _identityContext = identityContext;
    }

    [CommandDataValidationMethod(1, nameof(ValidateCurrencyAsync))]
    private async Task<BudgetResponse> ValidateCurrencyAsync(CancellationToken cancellationToken)
    {
        var currencyCode = (_command.Request.CurrencyCode ?? string.Empty).Trim().ToUpperInvariant();
        var currency = await _unitOfWork.CurrencyRepository.Query
            .AsNoTracking()
            .Where(c => c.Code == currencyCode)
            .Select(c => new { c.Code, c.IsInternal, c.IsActive })
            .FirstOrDefaultAsync(cancellationToken);
        if (currency == null)
        {
            return Response.Fail("Currency not found.", BudgetCommandHandlerErrorCodes.NotFound);
        }

        if (currency.IsInternal)
        {
            return Response.Fail("A budget holds money in real currencies -- never credits.", BudgetCommandHandlerErrorCodes.ValidationFailed);
        }

        return currency.IsActive
            ? Response.Ok()
            : Response.Fail($"{currency.Code} is not active.", BudgetCommandHandlerErrorCodes.ValidationFailed);
    }

    // A removed currency (soft-deleted) is filtered out here -- adding it back reopens that row.
    [CommandDataValidationMethod(2, nameof(ValidateNotHeldYetAsync))]
    private async Task<BudgetResponse> ValidateNotHeldYetAsync(CancellationToken cancellationToken)
    {
        var currencyCode = (_command.Request.CurrencyCode ?? string.Empty).Trim().ToUpperInvariant();
        var ownerId = _identityContext.CurrentUser.Id;
        return await _unitOfWork.BudgetRepository.Query
                .AnyAsync(b => b.OwnerId == ownerId && b.OwnerType == PartyType.BackOfficeUser && b.CurrencyCode == currencyCode, cancellationToken)
            ? Response.Fail($"Your budget already holds {currencyCode}.", BudgetCommandHandlerErrorCodes.ValidationFailed)
            : Response.Ok();
    }
}
