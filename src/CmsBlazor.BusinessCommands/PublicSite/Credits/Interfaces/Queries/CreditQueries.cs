using CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Requests;
using CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Responses;
using MediatR;

namespace CmsBlazor.BusinessCommands.PublicSite.Credits.Interfaces.Queries;

// No parameters -- always the calling consumer, resolved from their own token.
public record GetMyCreditQuery : IRequest<MyCreditResponse>;

public record GetMyCreditHistoryQuery(SearchCriteriaMyCreditHistoryRequest CriteriaRequest) : IRequest<MyCreditHistoryPaginatedResponse>;

// What creating one estimation costs right now.
public record GetEstimationPriceQuery : IRequest<EstimationPriceResponse>;

// The Credit product's variants on sale right now, each with its price per Point.
public record GetCreditOfferQuery : IRequest<CreditOfferResponse>;

// The calling consumer's own credit purchases, newest first -- including Pending ones, which haven't
// credited anything yet.
public record GetMyCreditPurchasesQuery(SearchCriteriaCreditPurchaseRequest CriteriaRequest) : IRequest<CreditPurchasePaginatedResponse>;
