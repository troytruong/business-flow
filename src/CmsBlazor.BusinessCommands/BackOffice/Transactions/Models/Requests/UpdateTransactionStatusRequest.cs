using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Requests;

public class UpdateTransactionStatusRequest
{
    public TransactionStatus Status { get; set; }
}
