using CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.Models.Requests;
using CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.Models.Responses;
using MediatR;

namespace CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.Interfaces.Commands;

// Always the calling consumer's own methods, resolved from their token.
public record CreateMyPaymentMethodCommand(CreateMyPaymentMethodRequest Request) : IRequest<MyPaymentMethodResponse>;

public record DeleteMyPaymentMethodCommand(Guid Id) : IRequest<MyPaymentMethodResponse>;
