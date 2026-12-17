using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Requests;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses;
using MediatR;

namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.Interfaces.Commands;

public record StoreEstimationCommand(List<StoreEstimationSupportItemPriceRequest> Items) : IRequest<EstimationResponse>;

public record UpdateEstimationFavouriteCommand(Guid Id, UpdateEstimationFavouriteRequest Request) : IRequest<EstimationResponse>;

public record UpdateEstimationAliasNameCommand(Guid Id, UpdateEstimationAliasNameRequest Request) : IRequest<EstimationResponse>;

public record ShareConsumerToEstimationCommand(Guid EstimationId, ShareConsumerToEstimationRequest Request) : IRequest<EstimationResponse>;

public record RemoveSharedConsumerFromEstimationCommand(Guid EstimationId, Guid SharedConsumerId) : IRequest<EstimationResponse>;

public record InviteSharedConsumerCommand(Guid EstimationId, Guid SharedConsumerId) : IRequest<EstimationResponse>;

// Anonymous -- Token is the invited person's only credential (see EstimationSharedConsumerEntity),
// there is no authenticated caller to key this off.
public record DeclineEstimationSharingCommand(string Token) : IRequest<EstimationSharedConsumerResponse>;
