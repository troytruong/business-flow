using CmsBlazor.BusinessCommands.Extensions;
using CmsBlazor.DataExecutionQueries.Repositories.Extensions;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Constants;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.Engine;

// Pays reward redemptions -- the same for every trigger: one Completed Reward transaction per
// redemption, from the campaign funder's budget to the consumer's credits, priced as the Credit
// product's default variant in the campaign's currency. Whether a redemption may be paid at all was
// already decided by its trigger (CampaignTriggerPipeline); this only moves the money.
//
// The funder is the acting user (a job has no HttpContext).
public sealed class RewardPayer
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<RewardPayer> _logger;

    public RewardPayer(ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork, ILogger<RewardPayer> logger)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    // Pays `payouts` oldest first -- so no trigger jumps the queue for a funder's budget -- each in
    // its own transaction. Returns how many were paid; what can't be paid right now (budget short,
    // not priced in the campaign's currency) stays Pending for the next run.
    public async Task<int> PayAsync(IEnumerable<PendingRewardPayout> payouts, CancellationToken cancellationToken)
    {
        var granted = 0;
        var prices = new Dictionary<string, SellableUnit>();
        foreach (var payout in payouts.OrderBy(p => p.IssuedAt))
        {
            if (!prices.TryGetValue(payout.CurrencyCode, out var sellable))
            {
                sellable = await _unitOfWork.VariantPriceRepository.FindSellableAsync(ProductCodes.Credit, null, payout.CurrencyCode, cancellationToken);
                prices[payout.CurrencyCode] = sellable;
            }

            // Not priced in the campaign's currency right now: it waits, like a short budget.
            if (sellable is not { CurrencyIsInternal: false })
            {
                continue;
            }

            if (await TryPayOutAsync(payout, sellable, cancellationToken))
            {
                granted++;
            }
        }

        return granted;
    }

    // Thrown inside the transaction to roll it back; caught right outside (through the unit of work's
    // wrapper -- see ExceptionExtensions).
    private sealed class PayoutAbortedException(string reason) : Exception(reason);

    // ONE transaction: the Reward transaction and its rows, the claim (Pending -> Granted), the
    // funder's budget debited the price (only what's available) and the consumer credited the points
    // -- both ledger rows naming the transaction. Budgets before credits, as everywhere else.
    private async Task<bool> TryPayOutAsync(PendingRewardPayout payout, SellableUnit sellable, CancellationToken cancellationToken)
    {
        try
        {
            await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                var transaction = new TransactionEntity
                {
                    Status = TransactionStatus.Completed,
                    TransactionType = TransactionType.Reward,
                    ReferenceEntityType = TransactionReferenceType.RewardRedemption,
                    ReferenceEntityId = payout.Id
                };
                // A snapshot of what was given and its price then -- points of the Credit product's
                // default variant, priced in the campaign's currency.
                sellable.SnapshotInto(transaction, payout.Points);
                await uow.TransactionRepository.AddAsync(transaction);

                await uow.TransactionPartyRepository.AddAsync(new TransactionPartyEntity
                {
                    TransactionId = transaction.Id,
                    FromPartyId = payout.FunderId,
                    FromPartyType = PartyType.BackOfficeUser,
                    FromPartyFullName = payout.FunderFullName ?? string.Empty,
                    ToPartyId = payout.ConsumerId,
                    ToPartyType = PartyType.Consumer,
                    ToPartyFullName = payout.ConsumerFullName ?? string.Empty
                });

                await uow.TransactionPaymentRepository.AddAsync(new TransactionPaymentEntity
                {
                    TransactionId = transaction.Id,
                    PaymentType = PaymentType.Budget,
                    PaymentMethodId = null,
                    Status = TransactionStatus.Completed,
                    PayerId = payout.FunderId,
                    PayerType = PartyType.BackOfficeUser
                });

                await uow.TransactionHistoryRepository.AddAsync(new TransactionHistoryEntity
                {
                    TransactionId = transaction.Id,
                    Status = TransactionStatus.Completed,
                    TransactionType = TransactionType.Reward
                });

                // Saved first so the redemption can point at it.
                await uow.SaveChangesAsync(ct);

                var now = DateTime.UtcNow;
                var claimed = await uow.RewardRedemptionRepository.Query
                    .Where(r => r.Id == payout.Id && r.Status == RewardRedemptionStatus.Pending)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(r => r.Status, RewardRedemptionStatus.Granted)
                        .SetProperty(r => r.TransactionId, transaction.Id)
                        .SetProperty(r => r.GrantedAt, now)
                        .SetProperty(r => r.ModifiedDate, now)
                        .SetProperty(r => r.ModifiedBy, payout.FunderId), ct);
                if (claimed == 0)
                {
                    throw new PayoutAbortedException("Already paid out or cancelled.");
                }

                var from = await uow.CurrencyRepository.LedgerMovementAsync(transaction, PartyType.BackOfficeUser, payout.FunderId, ct);
                var to = await uow.CurrencyRepository.LedgerMovementAsync(transaction, PartyType.Consumer, payout.ConsumerId, ct);
                if (from == null)
                {
                    throw new PayoutAbortedException("A reward is never paid in credits.");
                }

                if (!await uow.BudgetRepository.TryDebitAsync(
                        uow.BudgetHistoryRepository,
                        from.Account,
                        from.Amount,
                        transaction.Id,
                        $"Reward \"{payout.RewardEventName}\" ({payout.CampaignName}) for {payout.ConsumerFullName}.",
                        payout.FunderId,
                        ct))
                {
                    throw new PayoutAbortedException("The funder's budget doesn't cover it right now.");
                }

                await uow.CreditRepository.CreditAsync(
                    uow.CreditHistoryRepository,
                    to.Account,
                    to.Amount,
                    transaction.Id,
                    $"Reward: {payout.CampaignName} -- {payout.RewardEventName}",
                    payout.FunderId,
                    ct);

                await uow.SaveChangesAsync(ct);
            }, cancellationToken);
            return true;
        }
        catch (Exception ex) when (ex.Find<PayoutAbortedException>() is { } aborted)
        {
            // Rolled back -- nothing moved. A short budget or a missing price is retried next run.
            _logger.LogInformation("Reward redemption {RedemptionId} not paid out: {Reason}", payout.Id, aborted.Message);
            return false;
        }
        catch (Exception ex) when (ex.Has<DbUpdateException>())
        {
            _logger.LogWarning(ex, "Paying out reward redemption {RedemptionId} failed; retrying next run.", payout.Id);
            return false;
        }
    }

    // Pending -> Declined for good, giving its slot back to the campaign's limit -- for a redemption
    // its trigger says can no longer be paid.
    public async Task DeclineAsync(PendingRewardPayout payout, string reason, CancellationToken cancellationToken)
    {
        await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
        {
            var now = DateTime.UtcNow;
            var declined = await uow.RewardRedemptionRepository.Query
                .Where(r => r.Id == payout.Id && r.Status == RewardRedemptionStatus.Pending)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(r => r.Status, RewardRedemptionStatus.Declined)
                    .SetProperty(r => r.DeclineReason, reason)
                    .SetProperty(r => r.ModifiedDate, now), ct);
            if (declined > 0)
            {
                await uow.CampaignRepository.Query
                    .Where(c => c.Id == payout.CampaignId && c.IssuedRedemptions > 0)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(c => c.IssuedRedemptions, c => c.IssuedRedemptions - 1)
                        .SetProperty(c => c.ModifiedDate, now), ct);
            }
        }, cancellationToken);
    }
}
