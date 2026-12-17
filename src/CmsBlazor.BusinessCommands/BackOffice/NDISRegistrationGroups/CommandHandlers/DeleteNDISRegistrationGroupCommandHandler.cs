using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.CommandHandlers;

public class DeleteNDISRegistrationGroupCommandHandler :
    BaseHandler<NDISRegistrationGroupItemResult, NDISRegistrationGroupResponse>,
    IRequestHandler<DeleteNDISRegistrationGroupCommand, NDISRegistrationGroupResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<DeleteNDISRegistrationGroupCommandHandler> _logger;

    public DeleteNDISRegistrationGroupCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<DeleteNDISRegistrationGroupCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<NDISRegistrationGroupResponse> Handle(DeleteNDISRegistrationGroupCommand command, CancellationToken cancellationToken)
    {
        var entity = await _unitOfWork.NDISRegistrationGroupRepository.Query
            .QueryById(command.Id)
            .FirstAsync(cancellationToken); // it exists -- its validation handler checked

        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                await uow.NDISRegistrationGroupRepository.RemoveAsync(entity);
                await uow.SaveChangesAsync(ct);
                return Response.Ok("Registration group deleted successfully.");
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while deleting the registration group with ID {Id}.", command.Id);
            return Response.Fail("An error occurred while deleting the registration group.", NDISRegistrationGroupCommandHandlerErrorCodes.DeletionFailed);
        }
    }
}
