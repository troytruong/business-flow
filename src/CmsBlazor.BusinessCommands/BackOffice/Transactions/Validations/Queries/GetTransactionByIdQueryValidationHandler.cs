using CmsBlazor.BusinessCommands.BackOffice.Transactions.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Transactions.Validations.Queries;

// The transaction exists.
public class GetTransactionByIdQueryValidationHandler : BaseCommandHandlerDataValidation<GetTransactionByIdQuery, TransactionResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public GetTransactionByIdQueryValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        GetTransactionByIdQuery query)
        : base(query)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateTransactionExistsAsync))]
    private async Task<TransactionResponse> ValidateTransactionExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.TransactionRepository.Query.AnyAsync(t => t.Id == _command.Id, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Transaction not found.", TransactionQueryHandlerErrorCodes.NotFound);
}
