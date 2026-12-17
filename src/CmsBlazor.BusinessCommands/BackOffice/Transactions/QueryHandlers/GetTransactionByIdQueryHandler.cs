using CmsBlazor.BusinessCommands.BackOffice.Transactions.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses.DTOs.Transformations;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Transactions.QueryHandlers;

public class GetTransactionByIdQueryHandler : IRequestHandler<GetTransactionByIdQuery, TransactionResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<GetTransactionByIdQueryHandler> _logger;

    public GetTransactionByIdQueryHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<GetTransactionByIdQueryHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<TransactionResponse> Handle(GetTransactionByIdQuery query, CancellationToken cancellationToken)
    {
        var response = new TransactionResponse();
        try
        {
            // Materialized rather than projected because every enum here has to be rendered with
            // .ToString(), which cannot be combined with an enum-to-string column conversion
            // inside one server-translated Select -- same reasoning as
            // GetConsumerCreditHistoryQueryHandler.
            var transaction = await _unitOfWork.TransactionRepository.Query
                .AsNoTracking()
                .Include(t => t.TransactionParty)
                .Include(t => t.TransactionPayment)
                .Include(t => t.Histories)
                .FirstAsync(t => t.Id == query.Id, cancellationToken); // it exists -- its validation handler checked

            response.Data = transaction.ToItemResult();
            return response.Ok("Operation successful.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling GetTransactionByIdQuery for {Id}", query.Id);
            return response.Fail("An error occurred while processing the request.", TransactionQueryHandlerErrorCodes.InternalError);
        }
    }
}
