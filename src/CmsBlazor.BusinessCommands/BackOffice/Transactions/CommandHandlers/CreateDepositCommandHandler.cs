using CmsBlazor.BusinessCommands.BackOffice.Transactions.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.DataExecutionQueries.Repositories.Extensions;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Constants;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Security.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Transactions.CommandHandlers;

// An admin sells credits to a consumer -- any consumer, payment method or not -- paid out of the
// admin's own budget IN THE CURRENCY THEY CHOOSE: the sale's price (points x the variant's price in
// that currency), from the budget's balance in that currency. A variant is priced separately in each
// currency it's sold in; nothing converts between them.
//
// The transaction is created PENDING, moving nothing yet: the price is HELD on the admin's budget
// (Reserved), so the same money can't be promised twice, in ONE database transaction with the
// transaction rows. The money leaves the budget -- and the points reach the consumer -- only when an
// admin completes it, and the hold is returned if it is cancelled; see
// UpdateTransactionStatusCommandHandler. Keeping even a budget-paid sale Pending until completed is
// what lets an admin cancel a mistake: there is no manual credit adjustment to correct one.
//
// A deposit into a BUDGET is not made here: only a budget's owner deposits into it (see
// CreateBudgetDepositCommandHandler), so one admin can't top up another's.
public class CreateDepositCommandHandler :
    BaseHandler<TransactionItemResult, TransactionResponse>,
    IRequestHandler<CreateDepositCommand, TransactionResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly IConsumerUnitOfWork<BackOfficeIdentityEntity> _consumerUnitOfWork;
    private readonly IIdentityContext<BackOfficeIdentityEntity> _identityContext;
    private readonly ILogger<CreateDepositCommandHandler> _logger;

    public CreateDepositCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        IConsumerUnitOfWork<BackOfficeIdentityEntity> consumerUnitOfWork,
        IIdentityContext<BackOfficeIdentityEntity> identityContext,
        ILogger<CreateDepositCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _consumerUnitOfWork = consumerUnitOfWork;
        _identityContext = identityContext;
        _logger = logger;
    }

    public async Task<TransactionResponse> Handle(CreateDepositCommand command, CancellationToken cancellationToken)
    {
        // Validated before it gets here: annotations on the request, CreateDepositCommandValidationHandler.
        var request = command.Request;

        try
        {
            // Read inside the try: CurrentUser throws when there is no HttpContext, and that must
            // surface as this feature's error envelope rather than an unhandled 500.
            var admin = _identityContext.CurrentUser;

            // The consumer's name is snapshotted onto the party row.
            var consumerFullName = await _consumerUnitOfWork.ConsumerRepository.Query
                .AsNoTracking()
                .Where(c => c.Id == request.ToPartyId)
                .Select(c => c.FullName)
                .FirstAsync(cancellationToken);
            var sellable = await _unitOfWork.VariantPriceRepository.FindSellableAsync(ProductCodes.Credit, request.VariantId, request.CurrencyCode, cancellationToken);

            var payment = CreditSalePayment.FromSellersBudget(admin.Id, admin.FullName);
            var transaction = await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                var created = await uow.TransactionRepository.TryCreateCreditSaleAsync(
                    uow.BudgetRepository, sellable, request.Points, request.ToPartyId, consumerFullName, payment, admin.Id, ct);
                if (created != null)
                {
                    await uow.SaveChangesAsync(ct);
                }

                return created;
            }, cancellationToken);

            // The hold refused it: the budget's available balance doesn't cover the price.
            if (transaction == null)
            {
                var price = sellable.UnitPrice * request.Points;
                return Response.Fail(
                    $"Your {sellable.CurrencyCode} budget doesn't have {price:0.00} {sellable.CurrencyCode} available to sell {request.Points:0} credits.",
                    TransactionCommandHandlerErrorCodes.ValidationFailed);
            }

            var created = await _unitOfWork.TransactionRepository.Query
                .AsNoTracking()
                .Include(t => t.TransactionParty)
                .Include(t => t.TransactionPayment)
                .Include(t => t.Histories)
                .FirstAsync(t => t.Id == transaction.Id, cancellationToken);

            return await ToResponseAsync(created.ToItemResult());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling CreateDepositCommand to {ToPartyType} {ToPartyId}", request.ToPartyType, request.ToPartyId);
            return Response.Fail("An error occurred while processing the request.", TransactionCommandHandlerErrorCodes.InternalError);
        }
    }
}
