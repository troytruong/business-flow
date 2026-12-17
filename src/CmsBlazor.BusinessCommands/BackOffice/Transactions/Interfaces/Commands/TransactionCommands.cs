using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Requests;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses;
using MediatR;

namespace CmsBlazor.BusinessCommands.BackOffice.Transactions.Interfaces.Commands;

// The account being CREDITED is in the request. The paying account is the owner of the chosen
// payment method, resolved inside the handler and never supplied by the caller.
public record CreateDepositCommand(CreateDepositRequest Request) : IRequest<TransactionResponse>;

public record UpdateTransactionStatusCommand(Guid Id, UpdateTransactionStatusRequest Request) : IRequest<TransactionResponse>;

public record CreatePaymentMethodCommand(CreatePaymentMethodRequest Request) : IRequest<PaymentMethodResponse>;

public record DeletePaymentMethodCommand(Guid Id) : IRequest<PaymentMethodResponse>;
