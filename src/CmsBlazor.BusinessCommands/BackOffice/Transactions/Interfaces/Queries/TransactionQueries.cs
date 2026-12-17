using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Requests;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses;
using MediatR;

namespace CmsBlazor.BusinessCommands.BackOffice.Transactions.Interfaces.Queries;

public record GetTransactionByIdQuery(Guid Id) : IRequest<TransactionResponse>;

// PartyId is optional: no value means "every transaction", and it matches a party on EITHER side of
// TransactionPartyEntity, since "show me this account's transactions" means the ones it sent as
// well as the ones it received.
public record GetTransactionsQuery(SearchCriteriaTransactionRequest CriteriaRequest) : IRequest<TransactionPaginatedResponse>;

// A consumer's own payment methods -- kept for the consumer, never used to fund a deposit.
public record GetPaymentMethodsQuery(Guid ConsumerId, SearchCriteriaPaymentMethodRequest CriteriaRequest) : IRequest<PaymentMethodPaginatedResponse>;

// No parameters -- the owner is the calling admin, resolved from their own token in the handler.
public record GetMyPaymentMethodsQuery(SearchCriteriaPaymentMethodRequest CriteriaRequest) : IRequest<PaymentMethodPaginatedResponse>;
