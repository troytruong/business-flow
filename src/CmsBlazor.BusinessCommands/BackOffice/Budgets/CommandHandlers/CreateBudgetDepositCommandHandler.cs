using CmsBlazor.BusinessCommands.BackOffice.Budgets.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Security.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Budgets.CommandHandlers;

// The ONLY way money enters a budget: its owner deposits into it. Any back-office account can deposit
// into its own budget, and nobody can deposit into anybody else's.
//
// The money comes from outside the system, paid with one of the owner's own payment methods, in a
// currency the budget HOLDS -- one its owner has added (never credits). So the transaction has no From party and
// nothing is held: it is created PENDING, and the money lands in the budget's balance in that
// currency -- with an Incoming ledger row naming the transaction -- only when an admin completes it
// (confirming the money arrived); cancelling it moves nothing. See
// UpdateTransactionStatusCommandHandler.
public class CreateBudgetDepositCommandHandler :
    BaseHandler<TransactionItemResult, TransactionResponse>,
    IRequestHandler<CreateBudgetDepositCommand, TransactionResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<BackOfficeIdentityEntity> _identityContext;
    private readonly ILogger<CreateBudgetDepositCommandHandler> _logger;

    public CreateBudgetDepositCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        IIdentityContext<BackOfficeIdentityEntity> identityContext,
        ILogger<CreateBudgetDepositCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _identityContext = identityContext;
        _logger = logger;
    }

    public async Task<TransactionResponse> Handle(CreateBudgetDepositCommand command, CancellationToken cancellationToken)
    {
        // Validated before it gets here: annotations on the request, CreateBudgetDepositCommandValidationHandler.
        var request = command.Request;

        try
        {
            // Inside the try: CurrentUser throws when there is no HttpContext.
            var owner = _identityContext.CurrentUser;

            var currencyCode = request.CurrencyCode.Trim().ToUpperInvariant();
            var paymentMethod = await _unitOfWork.PaymentMethodRepository.Query
                .AsNoTracking()
                .FirstAsync(p => p.Id == request.PaymentMethodId, cancellationToken);

            var transactionId = await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                var transaction = new TransactionEntity
                {
                    Quantity = 1m,
                    Amount = request.Amount,
                    CurrencyCode = currencyCode,
                    Status = TransactionStatus.Pending,
                    TransactionType = TransactionType.Deposit,
                    ReferenceEntityId = null,
                    ReferenceEntityType = TransactionReferenceType.None
                };
                await uow.TransactionRepository.AddAsync(transaction);

                // From nobody in the system, to the owner.
                await uow.TransactionPartyRepository.AddAsync(new TransactionPartyEntity
                {
                    TransactionId = transaction.Id,
                    ToPartyId = owner.Id,
                    ToPartyType = PartyType.BackOfficeUser,
                    ToPartyFullName = owner.FullName ?? string.Empty
                });

                await uow.TransactionPaymentRepository.AddAsync(new TransactionPaymentEntity
                {
                    TransactionId = transaction.Id,
                    PaymentType = paymentMethod.PaymentType,
                    PaymentMethodId = paymentMethod.Id,
                    Status = TransactionStatus.Pending,
                    PayerId = owner.Id,
                    PayerType = PartyType.BackOfficeUser
                });

                await uow.TransactionHistoryRepository.AddAsync(new TransactionHistoryEntity
                {
                    TransactionId = transaction.Id,
                    Status = TransactionStatus.Pending,
                    TransactionType = TransactionType.Deposit
                });

                await uow.SaveChangesAsync(ct);
                return transaction.Id;
            }, cancellationToken);

            var created = await _unitOfWork.TransactionRepository.Query
                .AsNoTracking()
                .Include(t => t.TransactionParty)
                .Include(t => t.TransactionPayment)
                .Include(t => t.Histories)
                .FirstAsync(t => t.Id == transactionId, cancellationToken);

            return await ToResponseAsync(created.ToItemResult());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling CreateBudgetDepositCommand");
            return Response.Fail("An error occurred while processing the request.", TransactionCommandHandlerErrorCodes.InternalError);
        }
    }
}
