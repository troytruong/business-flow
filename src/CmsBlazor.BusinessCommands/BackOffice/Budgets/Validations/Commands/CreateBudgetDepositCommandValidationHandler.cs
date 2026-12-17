using CmsBlazor.BusinessCommands.BackOffice.Budgets.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.Security.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Budgets.Validations.Commands;

// Into an active real currency the caller's budget holds, an amount that currency can represent, paid with
// one of the caller's own active payment methods that brings money in from outside.
public class CreateBudgetDepositCommandValidationHandler : BaseCommandHandlerDataValidation<CreateBudgetDepositCommand, TransactionResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<BackOfficeIdentityEntity> _identityContext;

    public CreateBudgetDepositCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        IIdentityContext<BackOfficeIdentityEntity> identityContext,
        CreateBudgetDepositCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
        _identityContext = identityContext;
    }

    [CommandDataValidationMethod(1, nameof(ValidateCurrencyAsync))]
    private async Task<TransactionResponse> ValidateCurrencyAsync(CancellationToken cancellationToken)
    {
        var currencyCode = (_command.Request.CurrencyCode ?? string.Empty).Trim().ToUpperInvariant();
        var currency = await _unitOfWork.CurrencyRepository.Query
            .AsNoTracking()
            .Where(c => c.Code == currencyCode && c.IsActive && !c.IsInternal)
            .Select(c => new { c.Code, c.DecimalPlaces })
            .FirstOrDefaultAsync(cancellationToken);
        if (currency == null)
        {
            return Response.Fail("A budget holds money in an active real currency -- never credits.", TransactionCommandHandlerErrorCodes.ValidationFailed);
        }

        // Only into a currency the owner has added to their budget (removed ones are filtered out).
        var ownerId = _identityContext.CurrentUser.Id;
        if (!await _unitOfWork.BudgetRepository.Query
            .AnyAsync(b => b.OwnerId == ownerId && b.OwnerType == PartyType.BackOfficeUser && b.CurrencyCode == currency.Code, cancellationToken))
        {
            return Response.Fail($"Add {currency.Code} to your budget before depositing into it.", TransactionCommandHandlerErrorCodes.ValidationFailed);
        }

        return decimal.Round(_command.Request.Amount, currency.DecimalPlaces) != _command.Request.Amount
            ? Response.Fail($"{currency.Code} amounts have at most {currency.DecimalPlaces} decimal places.", TransactionCommandHandlerErrorCodes.ValidationFailed)
            : Response.Ok();
    }

    // Only the caller's own methods -- NotFound, not Forbidden, for anybody else's.
    [CommandDataValidationMethod(2, nameof(ValidatePaymentMethodAsync))]
    private async Task<TransactionResponse> ValidatePaymentMethodAsync(CancellationToken cancellationToken)
    {
        var ownerId = _identityContext.CurrentUser.Id;
        var paymentMethod = await _unitOfWork.PaymentMethodRepository.Query
            .AsNoTracking()
            .Where(p => p.Id == _command.Request.PaymentMethodId && p.OwnerType == PartyType.BackOfficeUser && p.OwnerId == ownerId)
            .Select(p => new { p.Status, p.PaymentType })
            .FirstOrDefaultAsync(cancellationToken);
        if (paymentMethod == null)
        {
            return Response.Fail("Payment method not found.", TransactionCommandHandlerErrorCodes.NotFound);
        }

        if (paymentMethod.Status != PaymentMethodStatus.Active)
        {
            return Response.Fail("That payment method is not active.", TransactionCommandHandlerErrorCodes.ValidationFailed);
        }

        // Money comes in from outside -- credit points aren't money.
        return paymentMethod.PaymentType is PaymentType.CreditPoint or PaymentType.Budget
            ? Response.Fail("Deposit with a card, cash or a bank transfer.", TransactionCommandHandlerErrorCodes.ValidationFailed)
            : Response.Ok();
    }
}
