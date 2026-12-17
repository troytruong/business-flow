using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Requests;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Responses;
using MediatR;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Interfaces.Commands;

public record CreateNDISSupportItemPriceCommand(CreateNDISSupportItemPriceRequest Request) : IRequest<NDISSupportItemPriceResponse>;

public record UpdateNDISSupportItemPriceCommand(Guid Id, UpdateNDISSupportItemPriceRequest Request) : IRequest<NDISSupportItemPriceResponse>;

public record DeleteNDISSupportItemPriceCommand(Guid Id) : IRequest<NDISSupportItemPriceResponse>;
