using CmsBlazor.BusinessCommands.BackOffice.Partners.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Partners.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Partners.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Partners.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.Partners.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Partners.QueryHandlers;

public class GetPartnerByPartnerIdQueryHandler :
    BaseHandler<PartnerItemResult, PartnerResponse>,
    IRequestHandler<GetPartnerByPartnerIdQuery, PartnerResponse>
{
    private readonly IBackOfficeUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<GetPartnerByPartnerIdQueryHandler> _logger;

    public GetPartnerByPartnerIdQueryHandler(
        IServiceProvider serviceProvider,
        IBackOfficeUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<GetPartnerByPartnerIdQueryHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<PartnerResponse> Handle(GetPartnerByPartnerIdQuery query, CancellationToken cancellationToken)
    {
        try
        {
            var partner = await _unitOfWork.PartnerRepository.Query
                .AsNoTracking()
                .Where(p => p.PartnerId == query.PartnerId)
                .FirstAsync(cancellationToken); // it exists -- its validation handler checked

            return await ToResponseAsync(partner.ToItemResult());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling GetPartnerByPartnerIdQuery for {PartnerId}", query.PartnerId);
            return Response.Fail("An error occurred while processing the request.", PartnerCommandHandlerErrorCodes.InternalError);
        }
    }
}
