using CmsBlazor.BusinessCommands.BackOffice.Budgets.QueryExtensions;
using CmsBlazor.BusinessCommands.BackOffice.Budgets.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Budgets.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Budgets.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.Budgets.Models.Responses;
using CmsBlazor.BusinessCommands.Extensions;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Security.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Budgets.CommandHandlers;

// The owner adds a currency to their OWN budget -- any active real currency, never credits -- which
// opens its balance at zero, ready for deposits. A currency the owner removed earlier is RESTORED
// (the same row, its ledger intact) rather than opened again, so the unique index never trips on it.
// Answers with the whole budget.
public class AddBudgetCurrencyCommandHandler : IRequestHandler<AddBudgetCurrencyCommand, BudgetResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<BackOfficeIdentityEntity> _identityContext;
    private readonly ILogger<AddBudgetCurrencyCommandHandler> _logger;

    public AddBudgetCurrencyCommandHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        IIdentityContext<BackOfficeIdentityEntity> identityContext,
        ILogger<AddBudgetCurrencyCommandHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _identityContext = identityContext;
        _logger = logger;
    }

    public async Task<BudgetResponse> Handle(AddBudgetCurrencyCommand command, CancellationToken cancellationToken)
    {
        var response = new BudgetResponse();
        // Validated before it gets here: annotations on the request, AddBudgetCurrencyCommandValidationHandler.
        var currencyCode = command.Request.CurrencyCode.Trim().ToUpperInvariant();

        try
        {
            // Inside the try: CurrentUser throws when there is no HttpContext.
            var owner = _identityContext.CurrentUser;

            bool added;
            try
            {
                added = await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
                {
                    // Removed earlier: bring that same row back. It's empty -- a CHECK constraint keeps
                    // a removed row at zero -- so it reopens exactly where its ledger left off.
                    var now = DateTime.UtcNow;
                    var restored = await uow.BudgetRepository.Query
                        .IgnoreQueryFilters()
                        .Where(b => b.OwnerId == owner.Id
                            && b.OwnerType == PartyType.BackOfficeUser
                            && b.CurrencyCode == currencyCode
                            && b.IsDeleted)
                        .ExecuteUpdateAsync(s => s
                            .SetProperty(b => b.IsDeleted, false)
                            .SetProperty(b => b.DeletedAt, (DateTime?)null)
                            .SetProperty(b => b.DeletedBy, (Guid?)null)
                            .SetProperty(b => b.ModifiedDate, now)
                            .SetProperty(b => b.ModifiedBy, owner.Id), ct);
                    if (restored > 0)
                    {
                        return true;
                    }

                    if (await uow.BudgetRepository.Query.AnyAsync(b => b.OwnerId == owner.Id
                        && b.OwnerType == PartyType.BackOfficeUser
                        && b.CurrencyCode == currencyCode, ct))
                    {
                        return false;
                    }

                    await uow.BudgetRepository.AddAsync(new BudgetEntity
                    {
                        OwnerId = owner.Id,
                        OwnerType = PartyType.BackOfficeUser,
                        CurrencyCode = currencyCode
                    });
                    await uow.SaveChangesAsync(ct);
                    return true;
                }, cancellationToken);
            }
            catch (Exception ex) when (ex.Has<DbUpdateException>())
            {
                // Two adds of the same currency raced, and the unique index let only the other one in.
                added = false;
            }

            // A concurrent add of the same currency got there first (the validation handler saw none).
            if (!added)
            {
                return response.Fail($"Your budget already holds {currencyCode}.", BudgetCommandHandlerErrorCodes.ValidationFailed);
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
            _logger.LogError(ex, "Error occurred while handling AddBudgetCurrencyCommand for {CurrencyCode}", currencyCode);
            return response.Fail("An error occurred while processing the request.", BudgetCommandHandlerErrorCodes.InternalError);
        }
    }
}
