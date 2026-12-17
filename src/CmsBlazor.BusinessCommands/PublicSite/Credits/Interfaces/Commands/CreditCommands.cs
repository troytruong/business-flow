using CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Requests;
using CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Responses;
using MediatR;

namespace CmsBlazor.BusinessCommands.PublicSite.Credits.Interfaces.Commands;

// Always for the calling consumer, resolved from their own token.
public record PurchaseCreditsCommand(PurchaseCreditsRequest Request) : IRequest<CreditPurchaseResponse>;
