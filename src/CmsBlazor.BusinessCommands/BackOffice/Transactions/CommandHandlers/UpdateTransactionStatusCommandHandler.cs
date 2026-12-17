using CmsBlazor.BusinessCommands.BackOffice.Transactions.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.DataExecutionQueries.Repositories.Extensions;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Security.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Transactions.CommandHandlers;

// Moves a transaction along its lifecycle (see TransactionStatusTransitions) and appends the move to
// TransactionHistoryEntity. Completing it moves the value -- the From party pays out of their hold,
// the To party receives, whatever the TransactionType -- and cancelling it gives the payer's hold
// back. Each side moves in its own units (CatalogueExtensions.LedgerMovementAsync): a budget moves
// the transaction's money in its currency, a consumer's credits move credits. A transaction with no
// From party -- an owner's budget deposit, a consumer buying credits with their own money -- has
// nothing held and only pays in.
//
// Everything happens in ONE database transaction: the transaction rows and both parties' balances
// all live in cms_blazor. The status move is a conditional update on "still in the status I
// validated", so of two concurrent requests only one gets past it and moves any money -- the other
// changes nothing and is told to reload.
public class UpdateTransactionStatusCommandHandler :
    BaseHandler<TransactionItemResult, TransactionResponse>,
    IRequestHandler<UpdateTransactionStatusCommand, TransactionResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<BackOfficeIdentityEntity> _identityContext;
    private readonly ILogger<UpdateTransactionStatusCommandHandler> _logger;

    public UpdateTransactionStatusCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        IIdentityContext<BackOfficeIdentityEntity> identityContext,
        ILogger<UpdateTransactionStatusCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _identityContext = identityContext;
        _logger = logger;
    }

    public async Task<TransactionResponse> Handle(UpdateTransactionStatusCommand command, CancellationToken cancellationToken)
    {
        var newStatus = command.Request.Status;

        try
        {
            // Untracked: every write below is a conditional ExecuteUpdate, which a tracked copy
            // would only go stale against.
            var transaction = await _unitOfWork.TransactionRepository.Query
                .AsNoTracking()
                .Include(t => t.TransactionParty)
                .FirstAsync(t => t.Id == command.Id, cancellationToken);

            // The move is allowed from this status, and both sides can move what they hold --
            // UpdateTransactionStatusCommandValidationHandler checked. The status change below is
            // conditional on the status observed here, so a concurrent move loses cleanly.
            var observedStatus = transaction.Status;
            var party = transaction.TransactionParty;

            // Read inside the try: CurrentUser throws when there is no HttpContext.
            var actingUserId = _identityContext.CurrentUser.Id;

            // What each side moves -- the same figures that were held at creation.
            LedgerMovement from = null;
            if (party.FromPartyId is { } fromId && party.FromPartyType is { } fromType)
            {
                from = await _unitOfWork.CurrencyRepository.LedgerMovementAsync(transaction, fromType, fromId, cancellationToken);
            }

            LedgerMovement to = null;
            if (party.ToPartyId is { } toId && party.ToPartyType is { } toType)
            {
                to = await _unitOfWork.CurrencyRepository.LedgerMovementAsync(transaction, toType, toId, cancellationToken);
            }

            return await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                var now = DateTime.UtcNow;

                // The write that decides everything else: it lands only if the status is still the
                // one validated above. Nothing has been written when it misses.
                var moved = await uow.TransactionRepository.Query
                    .Where(t => t.Id == transaction.Id && t.Status == observedStatus)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(t => t.Status, newStatus)
                        .SetProperty(t => t.ModifiedDate, now)
                        .SetProperty(t => t.ModifiedBy, actingUserId), ct);

                if (moved == 0)
                {
                    return Response.Fail(
                        "This transaction was changed by another request. Reload it and try again.",
                        TransactionCommandHandlerErrorCodes.ValidationFailed);
                }

                // The settlement follows the transaction, so a cancelled transaction never reads as
                // still owed.
                await uow.TransactionPaymentRepository.Query
                    .Where(p => p.TransactionId == transaction.Id)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(p => p.Status, newStatus)
                        .SetProperty(p => p.ModifiedDate, now)
                        .SetProperty(p => p.ModifiedBy, actingUserId), ct);

                await uow.TransactionHistoryRepository.AddAsync(new TransactionHistoryEntity
                {
                    TransactionId = transaction.Id,
                    Status = newStatus,
                    TransactionType = transaction.TransactionType
                });

                if (newStatus == TransactionStatus.Completed)
                {
                    await SettleAsync(uow, transaction, from, to, actingUserId, ct);
                }
                else if (newStatus == TransactionStatus.Cancelled
                    && from != null
                    && !await TryReleaseAsync(uow, from.Account, from.Amount, actingUserId, ct))
                {
                    // Cancelling moves nothing, so it is never blocked on this -- but Reserved no
                    // longer matches this party's open transactions and needs looking at.
                    _logger.LogWarning(
                        "Cancelled transaction {TransactionId} found less than {Amount} held for {PartyType} {PartyId}; nothing was released.",
                        transaction.Id, from.Amount, from.Account.PartyType, from.Account.PartyId);
                }

                await uow.SaveChangesAsync(ct);

                var updated = await uow.TransactionRepository.Query
                    .AsNoTracking()
                    .Include(t => t.TransactionParty)
                    .Include(t => t.TransactionPayment)
                    .Include(t => t.Histories)
                    .FirstAsync(t => t.Id == transaction.Id, ct);

                return await ToResponseAsync(updated.ToItemResult());
            }, cancellationToken);
        }
        catch (Exception ex) when (FindRejection(ex) is { } rejection)
        {
            return Response.Fail(rejection.Message, TransactionCommandHandlerErrorCodes.ValidationFailed);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling UpdateTransactionStatusCommand for {TransactionId}", command.Id);
            return Response.Fail("An error occurred while processing the request.", TransactionCommandHandlerErrorCodes.InternalError);
        }
    }

    // A transaction's party is a budget or a consumer's credits -- each moved by its own repository.
    private static Task<bool> TryReleaseAsync(
        ICmsUnitOfWork<BackOfficeIdentityEntity> uow, LedgerAccount account, decimal amount, Guid actingUserId, CancellationToken ct)
        => account.IsBudget
            ? uow.BudgetRepository.TryReleaseAsync(account, amount, actingUserId, ct)
            : uow.CreditRepository.TryReleaseAsync(account, amount, actingUserId, ct);

    private static Task<bool> TrySettleHoldAsync(
        ICmsUnitOfWork<BackOfficeIdentityEntity> uow, LedgerAccount account, decimal amount, Guid transactionId, string reason, Guid actingUserId, CancellationToken ct)
        => account.IsBudget
            ? uow.BudgetRepository.TrySettleHoldAsync(uow.BudgetHistoryRepository, account, amount, transactionId, reason, actingUserId, ct)
            : uow.CreditRepository.TrySettleHoldAsync(uow.CreditHistoryRepository, account, amount, transactionId, reason, actingUserId, ct);

    private static Task CreditAsync(
        ICmsUnitOfWork<BackOfficeIdentityEntity> uow, LedgerAccount account, decimal amount, Guid transactionId, string reason, Guid actingUserId, CancellationToken ct)
        => account.IsBudget
            ? uow.BudgetRepository.CreditAsync(uow.BudgetHistoryRepository, account, amount, transactionId, reason, actingUserId, ct)
            : uow.CreditRepository.CreditAsync(uow.CreditHistoryRepository, account, amount, transactionId, reason, actingUserId, ct);

    // Pays the recipient out of the payer's hold. The two balance rows are locked in a fixed order --
    // budgets before credits, then by owner id -- never payer-then-recipient: two transfers in
    // opposite directions between the same pair would otherwise deadlock. A transaction with no
    // recipient (a purchase, whose credits are consumed) only pays out; one with no payer (value from
    // outside the system) only pays in.
    private static async Task SettleAsync(
        ICmsUnitOfWork<BackOfficeIdentityEntity> uow,
        TransactionEntity transaction,
        LedgerMovement from,
        LedgerMovement to,
        Guid actingUserId,
        CancellationToken ct)
    {
        var reason = $"{transaction.TransactionType} transaction {transaction.Id} completed.";

        async Task PayOutAsync()
        {
            if (!await TrySettleHoldAsync(uow, from.Account, from.Amount, transaction.Id, reason, actingUserId, ct))
            {
                // Throwing rolls back the status move with it: never pay out what was not held for
                // this transaction.
                throw new TransactionRejectedException(
                    "The paying account no longer has the amount held for this transaction, so it cannot be completed. Cancel it instead.");
            }
        }

        Task PayInAsync() => CreditAsync(uow, to.Account, to.Amount, transaction.Id, reason, actingUserId, ct);

        if (from == null || to == null)
        {
            if (from != null)
            {
                await PayOutAsync();
            }

            if (to != null)
            {
                await PayInAsync();
            }

            return;
        }

        var fromTable = LockTable(from.Account);
        var toTable = LockTable(to.Account);
        var payerFirst = fromTable != toTable
            ? fromTable < toTable
            : from.Account.PartyId.CompareTo(to.Account.PartyId) < 0;

        if (payerFirst)
        {
            await PayOutAsync();
            await PayInAsync();
        }
        else
        {
            await PayInAsync();
            await PayOutAsync();
        }
    }

    private static int LockTable(LedgerAccount account)
        => account.IsBudget ? 0 : 1;

    // ExecuteInTransactionAsync wraps whatever the lambda throws, so look through the chain.
    private static TransactionRejectedException FindRejection(Exception ex)
    {
        for (var current = ex; current != null; current = current.InnerException)
        {
            if (current is TransactionRejectedException rejection)
            {
                return rejection;
            }
        }

        return null;
    }

    // Thrown from inside the database transaction to roll it back AND answer 400 rather than 520:
    // the request was understood, the state of the money just doesn't allow it.
    private sealed class TransactionRejectedException(string message) : Exception(message);
}
