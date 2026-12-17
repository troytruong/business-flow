using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.CommandHandlers;

public class UpdateNDISRegistrationGroupCommandHandler :
    BaseHandler<NDISRegistrationGroupItemResult, NDISRegistrationGroupResponse>,
    IRequestHandler<UpdateNDISRegistrationGroupCommand, NDISRegistrationGroupResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<UpdateNDISRegistrationGroupCommandHandler> _logger;

    public UpdateNDISRegistrationGroupCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<UpdateNDISRegistrationGroupCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<NDISRegistrationGroupResponse> Handle(UpdateNDISRegistrationGroupCommand command, CancellationToken cancellationToken)
    {
        var entity = await _unitOfWork.NDISRegistrationGroupRepository.Query
            .QueryById(command.Id)
            .FirstAsync(cancellationToken); // it exists -- its validation handler checked

        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                entity.RegistrationGroupNumber = command.Request.RegistrationGroupNumber;
                entity.RegistrationGroupName = command.Request.RegistrationGroupName;

                await uow.SaveChangesAsync(ct);

                return await ToResponseAsync(entity.ToItemResult());
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling UpdateNDISRegistrationGroupCommand for {Id}", command.Id);
            return Response.Fail("An error occurred while processing the request.", NDISRegistrationGroupCommandHandlerErrorCodes.InternalError);
        }
    }
}
