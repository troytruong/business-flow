using CmsBlazor.BusinessCommands.BackOffice.Transactions.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.Repositories.Extensions;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Transactions.Validations.Commands;

// It exists, the move is allowed from its current status, it has its parties, and each side can move
// what it holds. (Of two concurrent moves only one lands -- the handler's conditional update decides.)
public class UpdateTransactionStatusCommandValidationHandler : BaseCommandHandlerDataValidation<UpdateTransactionStatusCommand, TransactionResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public UpdateTransactionStatusCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        UpdateTransactionStatusCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateMoveAsync))]
    private async Task<TransactionResponse> ValidateMoveAsync(CancellationToken cancellationToken)
    {
        var transaction = await _unitOfWork.TransactionRepository.Query
            .AsNoTracking()
            .Include(t => t.TransactionParty)
            .FirstOrDefaultAsync(t => t.Id == _command.Id, cancellationToken);
        if (transaction == null)
        {
            return Response.Fail("Transaction not found.", TransactionCommandHandlerErrorCodes.NotFound);
        }

        if (!TransactionStatusTransitions.IsAllowed(transaction.Status, _command.Request.Status))
        {
            return Response.Fail($"A transaction cannot move from {transaction.Status} to {_command.Request.Status}.", TransactionCommandHandlerErrorCodes.ValidationFailed);
        }

        var party = transaction.TransactionParty;
        if (party == null)
        {
            return Response.Fail("Transaction is missing its parties.", TransactionCommandHandlerErrorCodes.InternalError);
        }

        if (party.FromPartyId is { } fromId && party.FromPartyType is { } fromType
            && await _unitOfWork.CurrencyRepository.LedgerMovementAsync(transaction, fromType, fromId, cancellationToken) == null)
        {
            return Response.Fail("This transaction is in credits, which no budget can pay.", TransactionCommandHandlerErrorCodes.ValidationFailed);
        }

        return party.ToPartyId is { } toId && party.ToPartyType is { } toType
            && await _unitOfWork.CurrencyRepository.LedgerMovementAsync(transaction, toType, toId, cancellationToken) == null
            ? Response.Fail("This transaction is in credits, which no budget can receive.", TransactionCommandHandlerErrorCodes.ValidationFailed)
            : Response.Ok();
    }
}
