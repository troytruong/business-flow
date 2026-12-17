using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.BackOffice.Transactions.Validations;

// The one place that decides which status moves are legal. An explicit map rather than comparing
// enum values: a member's position must never decide what is allowed -- Cancelled, added last, is
// reachable from Pending but must not count as "after" Completed.
public static class TransactionStatusTransitions
{
    private static readonly IReadOnlyDictionary<TransactionStatus, TransactionStatus[]> Allowed =
        new Dictionary<TransactionStatus, TransactionStatus[]>
        {
            // Completed straight from Pending is allowed: a cash deposit has nothing to process.
            [TransactionStatus.Pending] = [TransactionStatus.Processing, TransactionStatus.Completed, TransactionStatus.Cancelled],
            // Cancelled is still reachable here -- a card can be declined while it is being confirmed,
            // and otherwise the only way out of Processing would force the money to move.
            [TransactionStatus.Processing] = [TransactionStatus.Completed, TransactionStatus.Cancelled],
            [TransactionStatus.Completed] = [],
            [TransactionStatus.Cancelled] = []
        };

    public static bool IsAllowed(TransactionStatus from, TransactionStatus to)
        => Allowed.TryGetValue(from, out var targets) && targets.Contains(to);
}
