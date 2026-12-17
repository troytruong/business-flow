using CmsBlazor.BusinessCommands.BackOffice.Partners.Models.Requests;
using CmsBlazor.BusinessCommands.BackOffice.Partners.Models.Responses;
using MediatR;

namespace CmsBlazor.BusinessCommands.BackOffice.Partners.Interfaces.Queries;

// Queries by the external business identifier (PartnerId), not the internal Guid Id — partners
// and every other Partner endpoint (rotate/status) address a partner by PartnerId.
public record GetPartnerByPartnerIdQuery(string PartnerId) : IRequest<PartnerResponse>;

public record GetPartnersQuery(SearchCriteriaPartnerRequest CriteriaRequest) : IRequest<PartnerPaginatedResponse>;
