using CmsBlazor.BusinessCommands.BackOffice.Partners.Models.Requests;
using CmsBlazor.BusinessCommands.BackOffice.Partners.Models.Responses;
using MediatR;

namespace CmsBlazor.BusinessCommands.BackOffice.Partners.Interfaces.Commands;

public record CreatePartnerCommand(CreatePartnerRequest Request) : IRequest<PartnerCredentialResponse>;

public record RotatePartnerSecretCommand(string PartnerId, RotatePartnerSecretRequest Request) : IRequest<PartnerCredentialResponse>;

public record SetPartnerStatusCommand(string PartnerId, SetPartnerStatusRequest Request) : IRequest<PartnerResponse>;

public record UpdatePartnerCommand(string PartnerId, UpdatePartnerRequest Request) : IRequest<PartnerResponse>;

public record DeletePartnerCommand(string PartnerId) : IRequest<PartnerResponse>;
