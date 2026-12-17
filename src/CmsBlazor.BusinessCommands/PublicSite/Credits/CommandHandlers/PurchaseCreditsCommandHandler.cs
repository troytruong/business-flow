using CmsBlazor.BusinessCommands.PublicSite.Credits.Interfaces.Commands;
using CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Responses;
using CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Responses.DTOs.Transformations;
using CmsBlazor.DataExecutionQueries.Repositories.Extensions;
using CmsBlazor.Database.Cms.Constants;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Security.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.PublicSite.Credits.CommandHandlers;

// A consumer buys credits: the same credit sale an admin makes from the BackOffice
// (CreditSaleExtensions), but paid with the consumer's OWN money through one of their own payment
// methods -- from outside the system, so no budget is involved (budgets only grow through their
// owner's deposits) and the transaction has no From party. There is no payment gateway, so the
// purchase is created PENDING and credits nothing until an admin confirms the money arrived and
// completes it.
public class PurchaseCreditsCommandHandler : IRequestHandler<PurchaseCreditsCommand, CreditPurchaseResponse>
{
    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<ConsumerIdentityEntity> _identityContext;
    private readonly ILogger<PurchaseCreditsCommandHandler> _logger;

    public PurchaseCreditsCommandHandler(
        ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork,
        IIdentityContext<ConsumerIdentityEntity> identityContext,
        ILogger<PurchaseCreditsCommandHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _identityContext = identityContext;
        _logger = logger;
    }

    public async Task<CreditPurchaseResponse> Handle(PurchaseCreditsCommand command, CancellationToken cancellationToken)
    {
        var response = new CreditPurchaseResponse();
        // Validated before it gets here: annotations on the request, PurchaseCreditsCommandValidationHandler
        // (the caller's own active method, the variant on sale in that currency).
        var request = command.Request;

        try
        {
            // Inside the try: CurrentUser throws when there is no HttpContext.
            var consumer = _identityContext.CurrentUser;

            var paymentMethod = await _unitOfWork.PaymentMethodRepository.Query
                .AsNoTracking()
                .FirstAsync(p => p.Id == request.PaymentMethodId, cancellationToken);
            var sellable = await _unitOfWork.VariantPriceRepository.FindSellableAsync(ProductCodes.Credit, request.VariantId, request.CurrencyCode, cancellationToken);

            var payment = CreditSalePayment.ByConsumer(consumer.Id, paymentMethod);

            // Nothing is held for a purchase paid from outside the system, so this never refuses.
            var transaction = await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                var created = await uow.TransactionRepository.TryCreateCreditSaleAsync(
                    uow.BudgetRepository, sellable, request.Points, consumer.Id, consumer.FullName, payment, consumer.Id, ct);
                await uow.SaveChangesAsync(ct);
                return created;
            }, cancellationToken);

            var created = await _unitOfWork.TransactionRepository.Query
                .AsNoTracking()
                .Include(t => t.TransactionPayment)
                .FirstAsync(t => t.Id == transaction.Id, cancellationToken);

            response.Data = created.ToCreditPurchaseItemResult();
            return response.Ok("Operation successful.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling PurchaseCreditsCommand");
            return response.Fail("An error occurred while processing the request.", CreditCommandHandlerErrorCodes.InternalError);
        }
    }
}
