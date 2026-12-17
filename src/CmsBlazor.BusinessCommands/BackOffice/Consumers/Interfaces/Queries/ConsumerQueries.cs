using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Requests;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses;
using MediatR;

namespace CmsBlazor.BusinessCommands.BackOffice.Consumers.Interfaces.Queries;

public record GetConsumerByIdQuery(Guid Id) : IRequest<ConsumerResponse>;

public record GetConsumersQuery(SearchCriteriaConsumerRequest CriteriaRequest) : IRequest<ConsumerPaginatedResponse>;

public record GetConsumerConsentHistoryQuery(Guid ConsumerId, SearchCriteriaConsumerConsentHistoryRequest CriteriaRequest) : IRequest<ConsumerConsentHistoryPaginatedResponse>;

public record GetConsumerCreditQuery(Guid ConsumerId) : IRequest<ConsumerCreditResponse>;

public record GetConsumerCreditHistoryQuery(Guid ConsumerId, SearchCriteriaConsumerCreditHistoryRequest CriteriaRequest) : IRequest<ConsumerCreditHistoryPaginatedResponse>;
