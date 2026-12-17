using CmsBlazor.BusinessCommands.BackOffice.Budgets.Models.Requests;
using CmsBlazor.BusinessCommands.BackOffice.Budgets.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses;
using MediatR;

namespace CmsBlazor.BusinessCommands.BackOffice.Budgets.Interfaces.Commands;

// Always into the CALLER's own budget.
public record CreateBudgetDepositCommand(CreateBudgetDepositRequest Request) : IRequest<TransactionResponse>;

// Adds a currency to the CALLER's own budget; answers with the whole budget.
public record AddBudgetCurrencyCommand(AddBudgetCurrencyRequest Request) : IRequest<BudgetResponse>;

// Removes a currency from the CALLER's own budget while it is empty; answers with the whole budget.
public record RemoveBudgetCurrencyCommand(string CurrencyCode) : IRequest<BudgetResponse>;

// Removes one of the caller's OWN payment methods -- never anybody else's, never a consumer's.
public record DeleteMyPaymentMethodCommand(Guid Id) : IRequest<PaymentMethodResponse>;
