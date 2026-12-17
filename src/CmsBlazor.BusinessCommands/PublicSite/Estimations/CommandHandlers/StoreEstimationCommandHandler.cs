using CmsBlazor.BusinessCommands.PublicSite.Estimations.Interfaces.Commands;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.DataExecutionQueries.Repositories.Extensions;
using CmsBlazor.Database.Cms.Constants;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Security.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.CommandHandlers;

// Creating an estimation is a PURCHASE: the Estimation product (ProductCodes.Estimation) is paid for
// with the consumer's credits at its current price. The purchase is simply a Paid transaction -- it
// references the estimation it bought and snapshots the product's code, name and unit price. The
// estimation, the credit debit and that transaction all commit in ONE database transaction -- every
// one of those tables lives in cms_blazor -- so there is never an estimation without its payment or
// the other way round. The credits are consumed: the transaction has no recipient. Only the creating
// owner pays; being shared an estimation later costs nothing.
public class StoreEstimationCommandHandler :
    BaseHandler<EstimationItemResult, EstimationResponse>,
    IRequestHandler<StoreEstimationCommand, EstimationResponse>
{
    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<ConsumerIdentityEntity> _identityContext;
    private readonly ILogger<StoreEstimationCommandHandler> _logger;

    public StoreEstimationCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork,
        IIdentityContext<ConsumerIdentityEntity> identityContext,
        ILogger<StoreEstimationCommandHandler> logger) : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _identityContext = identityContext;
        _logger = logger;
    }

    public async Task<EstimationResponse> Handle(StoreEstimationCommand command, CancellationToken cancellationToken)
    {
        try
        {
            // Validated before it gets here: annotations on the lines, StoreEstimationCommandValidationHandler
            // (every price exists, no adjusted price above the catalogue's, estimations on sale).
            var consumer = _identityContext.CurrentUser;

            var priceIds = command.Items.Select(i => i.LiveNDISSupportItemPriceId).Distinct().ToList();
            // Read-only lookup, so AsNoTracking: each line snapshots the price's values (below) and
            // only sets the LiveNDISSupportItemPriceId FK — the price entity is never attached to the
            // new graph, so there's no re-insertion risk to guard against.
            var prices = await _unitOfWork.NDISSupportItemPriceRepository.Query
                .AsNoTracking()
                .Include(p => p.NDISSupportItem)
                .Where(p => priceIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id, cancellationToken);

            var estimation = new EstimationEntity
            {
                OwnerId = consumer.Id,
                OwnerFullName = consumer.FullName,
                OwnerEmail = consumer.Email
            };

            foreach (var item in command.Items)
            {
                var price = prices[item.LiveNDISSupportItemPriceId];
                // A consumer-entered PriceLimit overrides the catalogue's current price for this
                // line's snapshot; otherwise fall back to the catalogue price, as before.
                var priceLimit = item.PriceLimit ?? price.PriceLimit;
                estimation.EstimationSupportItemPrices.Add(new EstimationSupportItemPriceEntity
                {
                    LiveNDISSupportItemPriceId = item.LiveNDISSupportItemPriceId,
                    // Snapshot the price/item values as they are right now — the line must not shift
                    // if the catalogue is re-imported later.
                    NDISSupportItemId = price.NDISSupportItemId,
                    SupportItemNumber = price.NDISSupportItem.SupportItemNumber,
                    Jurisdiction = price.Jurisdiction,
                    PriceLimit = priceLimit,
                    Quantity = item.Quantity,
                    Subtotal = priceLimit.HasValue ? priceLimit.Value * item.Quantity : null
                });
            }

            // What an estimation costs right now: the Estimation product's DEFAULT variant's current
            // price per Each, while everything it depends on is active. Read before the transaction
            // opens, like the catalogue prices above; the transaction snapshots exactly what was read
            // here, even if an admin changes the catalogue meanwhile. Estimations are paid in the
            // INTERNAL currency (credits): the variant's CREDIT price -- any price it also has in a
            // real currency isn't what a consumer pays here.
            var sellable = await _unitOfWork.VariantPriceRepository.FindSellableAsync(ProductCodes.Estimation, null, CurrencyCodes.Credit, cancellationToken);

            return await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                // Assigns transaction.Id without saving, so the ledger row below can name it.
                var transaction = new TransactionEntity
                {
                    // A purchase is instant: nothing is held and there is nothing to cancel.
                    Status = TransactionStatus.Completed,
                    TransactionType = TransactionType.Paid,
                    // Pointed at the estimation below, once it has its id.
                    ReferenceEntityType = TransactionReferenceType.Estimation
                };
                // Copies, not links: the transaction must read as it happened whatever later happens
                // to the catalogue. One Each; Amount = the unit price.
                sellable.SnapshotInto(transaction, 1m);
                await uow.TransactionRepository.AddAsync(transaction);

                // First, so nothing has been saved when it fails: the conditional update matched no
                // row and the transaction commits empty.
                if (!await uow.CreditRepository.TryDebitAsync(
                        uow.CreditHistoryRepository,
                        LedgerAccount.Credits(consumer.Id),
                        transaction.Amount,
                        transaction.Id,
                        $"Estimation purchase (transaction {transaction.Id}).",
                        consumer.Id,
                        ct))
                {
                    var available = await uow.CreditRepository.Query
                        .AsNoTracking()
                        .Where(c => c.OwnerId == consumer.Id && c.OwnerType == PartyType.Consumer)
                        .Select(c => (decimal?)(c.Balance - c.Reserved))
                        .FirstOrDefaultAsync(ct) ?? 0m;

                    return Response.Fail(
                        $"You need {transaction.Amount:0.##} credits to create an estimation; you have {available:0.##} available.",
                        EstimationCommandHandlerErrorCodes.ValidationFailed);
                }

                // Adding the header cascades the populated EstimationSupportItemPrices
                // collection — EF inserts every line item in the same SaveChanges call.
                await uow.EstimationRepository.AddAsync(estimation);

                // From the consumer, to nobody: the credits are consumed.
                await uow.TransactionPartyRepository.AddAsync(new TransactionPartyEntity
                {
                    TransactionId = transaction.Id,
                    FromPartyId = consumer.Id,
                    FromPartyType = PartyType.Consumer,
                    FromPartyFullName = consumer.FullName ?? string.Empty
                });

                await uow.TransactionHistoryRepository.AddAsync(new TransactionHistoryEntity
                {
                    TransactionId = transaction.Id,
                    Status = TransactionStatus.Completed,
                    TransactionType = TransactionType.Paid
                });

                // What was bought -- AddAsync gave the estimation its id above.
                transaction.ReferenceEntityId = estimation.Id;

                await uow.SaveChangesAsync(ct);

                return await ToResponseAsync(estimation.ToItemResult(consumer.Id));
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling StoreEstimationCommand");
            return Response.Fail("An error occurred while processing the request.", EstimationCommandHandlerErrorCodes.InternalError);
        }
    }
}
