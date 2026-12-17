using CmsBlazor.BusinessCommands.BackOffice.Budgets.QueryExtensions;
using CmsBlazor.BusinessCommands.BackOffice.Budgets.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Budgets.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Budgets.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.Budgets.Models.Responses;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Security.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Budgets.QueryHandlers;

// A back-office account's budget: one balance per currency it holds -- the currencies its owner has
// added (see AddBudgetCurrencyCommandHandler), zero until money arrives. A new account's budget holds
// none yet, which is an empty list, not a 404: only an unknown account 404s.
public class GetBudgetQueryHandler : IRequestHandler<GetBudgetQuery, BudgetResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly IBackOfficeUnitOfWork<BackOfficeIdentityEntity> _backOfficeUnitOfWork;
    private readonly IIdentityContext<BackOfficeIdentityEntity> _identityContext;
    private readonly ILogger<GetBudgetQueryHandler> _logger;

    public GetBudgetQueryHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        IBackOfficeUnitOfWork<BackOfficeIdentityEntity> backOfficeUnitOfWork,
        IIdentityContext<BackOfficeIdentityEntity> identityContext,
        ILogger<GetBudgetQueryHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _backOfficeUnitOfWork = backOfficeUnitOfWork;
        _identityContext = identityContext;
        _logger = logger;
    }

    public async Task<BudgetResponse> Handle(GetBudgetQuery query, CancellationToken cancellationToken)
    {
        var response = new BudgetResponse();
        try
        {
            // Inside the try: CurrentUser throws when there is no HttpContext.
            var ownerId = query.OwnerId ?? _identityContext.CurrentUser.Id;

            var fullName = await _backOfficeUnitOfWork.BackOfficeUserRepository.Query
                .AsNoTracking()
                .Where(u => u.Id == ownerId && !u.IsDeleted)
                .Select(u => u.FullName)
                .FirstAsync(cancellationToken); // it exists -- its validation handler checked

            response.Data = new BudgetItemResult
            {
                OwnerId = ownerId,
                FullName = fullName ?? string.Empty,
                Balances = await _unitOfWork.BudgetRepository.Query
                    .OwnedBy(ownerId)
                    .OrderBy(b => b.CurrencyCode)
                    .ToBalanceItemResultQueryable(
                        _unitOfWork.CurrencyRepository.Query,
                        _unitOfWork.TransactionRepository.Query.OpenDepositsInto(ownerId))
                    .ToListAsync(cancellationToken)
            };
            return response.Ok("Operation successful.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling GetBudgetQuery for {OwnerId}", query.OwnerId);
            return response.Fail("An error occurred while processing the request.", BudgetQueryHandlerErrorCodes.InternalError);
        }
    }
}
