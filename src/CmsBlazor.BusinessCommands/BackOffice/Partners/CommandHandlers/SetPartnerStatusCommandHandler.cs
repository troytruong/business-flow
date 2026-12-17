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

public class SetPartnerStatusCommandHandler :
    BaseHandler<PartnerItemResult, PartnerResponse>,
    IRequestHandler<SetPartnerStatusCommand, PartnerResponse>
{
    private readonly IBackOfficeUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<SetPartnerStatusCommandHandler> _logger;

    public SetPartnerStatusCommandHandler(
        IServiceProvider serviceProvider,
        IBackOfficeUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<SetPartnerStatusCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<PartnerResponse> Handle(SetPartnerStatusCommand command, CancellationToken cancellationToken)
    {
        // It exists -- its validation handler checked.
        var partner = await _unitOfWork.PartnerRepository.Query
            .FirstAsync(p => p.PartnerId == command.PartnerId, cancellationToken);

        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                partner.IsActive = command.Request.IsActive;

                await uow.SaveChangesAsync(ct);

                return await ToResponseAsync(partner.ToItemResult());
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling SetPartnerStatusCommand for {PartnerId}", command.PartnerId);
            return Response.Fail("An error occurred while processing the request.", PartnerCommandHandlerErrorCodes.InternalError);
        }
    }
}
