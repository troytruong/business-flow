using CmsBlazor.BusinessCommands.BackOffice.Partners.Interfaces.Commands;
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

namespace CmsBlazor.BusinessCommands.BackOffice.Partners.CommandHandlers;

public class UpdatePartnerCommandHandler :
    BaseHandler<PartnerItemResult, PartnerResponse>,
    IRequestHandler<UpdatePartnerCommand, PartnerResponse>
{
    private readonly IBackOfficeUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<UpdatePartnerCommandHandler> _logger;

    public UpdatePartnerCommandHandler(
        IServiceProvider serviceProvider,
        IBackOfficeUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<UpdatePartnerCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<PartnerResponse> Handle(UpdatePartnerCommand command, CancellationToken cancellationToken)
    {
        // It exists -- its validation handler checked.
        var partner = await _unitOfWork.PartnerRepository.Query
            .FirstAsync(p => p.PartnerId == command.PartnerId, cancellationToken);

        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                partner.Name = command.Request.Name;
                partner.Scopes = command.Request.Scopes;

                await uow.SaveChangesAsync(ct);

                return await ToResponseAsync(partner.ToItemResult());
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling UpdatePartnerCommand for {PartnerId}", command.PartnerId);
            return Response.Fail("An error occurred while processing the request.", PartnerCommandHandlerErrorCodes.InternalError);
        }
    }
}
