using CmsBlazor.BusinessCommands.BackOffice.Partners.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Partners.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Partners.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Partners.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Partners.CommandHandlers;

public class DeletePartnerCommandHandler :
    BaseHandler<PartnerItemResult, PartnerResponse>,
    IRequestHandler<DeletePartnerCommand, PartnerResponse>
{
    private readonly IBackOfficeUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<DeletePartnerCommandHandler> _logger;

    public DeletePartnerCommandHandler(
        IServiceProvider serviceProvider,
        IBackOfficeUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<DeletePartnerCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<PartnerResponse> Handle(DeletePartnerCommand command, CancellationToken cancellationToken)
    {
        var partner = await _unitOfWork.PartnerRepository.Query
            .FirstOrDefaultAsync(p => p.PartnerId == command.PartnerId, cancellationToken);

        if (partner == null)
        {
            return Response.Ok("Partner not found or already deleted.");
        }

        return await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
        {
            try
            {
                await uow.PartnerRepository.RemoveAsync(partner);
                await uow.SaveChangesAsync(ct);
                return Response.Ok("Partner deleted successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while deleting partner {PartnerId}.", command.PartnerId);
                return Response.Fail("An error occurred while deleting the partner.", PartnerCommandHandlerErrorCodes.DeletionFailed);
            }
        }, cancellationToken);
    }
}
