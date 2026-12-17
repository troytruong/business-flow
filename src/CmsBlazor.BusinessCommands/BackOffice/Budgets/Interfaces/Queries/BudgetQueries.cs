using CmsBlazor.BusinessCommands.BackOffice.Budgets.Models.Requests;
using CmsBlazor.BusinessCommands.BackOffice.Budgets.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Requests;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses;
using MediatR;

namespace CmsBlazor.BusinessCommands.BackOffice.Budgets.Interfaces.Queries;

// OwnerId null means the CALLER, resolved from their own token -- the browser never learns its own
// user id, so "my budget" can't be asked for by id.
public record GetBudgetQuery(Guid? OwnerId) : IRequest<BudgetResponse>;

// CurrencyCode null lists every currency's movements.
public record GetBudgetHistoryQuery(Guid? OwnerId, SearchCriteriaBudgetHistoryRequest CriteriaRequest) : IRequest<BudgetHistoryPaginatedResponse>;

// The currencies a budget can hold -- every active real one, never credits -- for any account to add.
public record GetBudgetCurrenciesQuery(SearchCriteriaCurrencyRequest CriteriaRequest) : IRequest<CurrencyPaginatedResponse>;

// The caller's own deposits into their budget, newest first -- Pending ones included.
public record GetMyBudgetDepositsQuery(SearchCriteriaBudgetDepositRequest CriteriaRequest) : IRequest<TransactionPaginatedResponse>;
