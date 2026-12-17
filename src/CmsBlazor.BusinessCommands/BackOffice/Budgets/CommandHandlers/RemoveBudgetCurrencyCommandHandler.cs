using CmsBlazor.BusinessCommands.BackOffice.Budgets.QueryExtensions;
using CmsBlazor.BusinessCommands.BackOffice.Budgets.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Budgets.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Budgets.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.Budgets.Models.Responses;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Security.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Budgets.CommandHandlers;

// The owner removes a currency from their OWN budget -- only while it is EMPTY: nothing in it,
// nothing held for a pending sale, and no deposit into it still open. The row is soft-deleted, never
// dropped, so its ledger stays readable in the budget's history; adding the currency back restores
// it. Answers with the whole budget.
//
// The emptiness check and the removal are ONE conditional ExecuteUpdate, so money that arrives or is
// held in the meantime makes it match nothing. A deposit created in the gap between the open-deposit
// check and the removal is harmless too: completing it puts the currency back (see
// PartyLedgerExtensions.CreditAsync).
public class RemoveBudgetCurrencyCommandHandler : IRequestHandler<RemoveBudgetCurrencyCommand, BudgetResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<BackOfficeIdentityEntity> _identityContext;
    private readonly ILogger<RemoveBudgetCurrencyCommandHandler> _logger;

    public RemoveBudgetCurrencyCommandHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        IIdentityContext<BackOfficeIdentityEntity> identityContext,
        ILogger<RemoveBudgetCurrencyCommandHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _identityContext = identityContext;
        _logger = logger;
    }

    public async Task<BudgetResponse> Handle(RemoveBudgetCurrencyCommand command, CancellationToken cancellationToken)
    {
        var response = new BudgetResponse();
        var currencyCode = (command.CurrencyCode ?? string.Empty).Trim().ToUpperInvariant();

        try
        {
            // Inside the try: CurrentUser throws when there is no HttpContext.
            var owner = _identityContext.CurrentUser;

            // It holds the currency, with no open deposit -- RemoveBudgetCurrencyCommandValidationHandler
            // checked. Empty is checked HERE, by the update itself, so nothing can land in between.
            var now = DateTime.UtcNow;
            var removed = await _unitOfWork.BudgetRepository.Query
                .Where(b => b.OwnerId == owner.Id
                    && b.OwnerType == PartyType.BackOfficeUser
                    && b.CurrencyCode == currencyCode
                    && b.Balance == 0m
                    && b.Reserved == 0m)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(b => b.IsDeleted, true)
                    .SetProperty(b => b.DeletedAt, now)
                    .SetProperty(b => b.DeletedBy, owner.Id)
                    .SetProperty(b => b.ModifiedDate, now)
                    .SetProperty(b => b.ModifiedBy, owner.Id), cancellationToken);
            if (removed == 0)
            {
                return response.Fail(
                    $"Your {currencyCode} balance has to be empty -- nothing in it and nothing held -- before you can remove it.",
                    BudgetCommandHandlerErrorCodes.ValidationFailed);
            }

            response.Data = new BudgetItemResult
            {
                OwnerId = owner.Id,
                FullName = owner.FullName ?? string.Empty,
                Balances = await _unitOfWork.BudgetRepository.Query
                    .OwnedBy(owner.Id)
                    .OrderBy(b => b.CurrencyCode)
                    .ToBalanceItemResultQueryable(
                        _unitOfWork.CurrencyRepository.Query,
                        _unitOfWork.TransactionRepository.Query.OpenDepositsInto(owner.Id))
                    .ToListAsync(cancellationToken)
            };
            return response.Ok("Operation successful.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling RemoveBudgetCurrencyCommand for {CurrencyCode}", currencyCode);
            return response.Fail("An error occurred while processing the request.", BudgetCommandHandlerErrorCodes.InternalError);
        }
    }
}
