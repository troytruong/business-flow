using CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.Models.Requests;
using CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.Models.Responses;
using MediatR;

namespace CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.Interfaces.Queries;

public record GetMyPaymentMethodsQuery(SearchCriteriaMyPaymentMethodRequest CriteriaRequest) : IRequest<MyPaymentMethodPaginatedResponse>;
