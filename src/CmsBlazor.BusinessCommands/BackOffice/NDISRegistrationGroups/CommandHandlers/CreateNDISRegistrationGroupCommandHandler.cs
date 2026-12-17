using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.CommandHandlers;

public class CreateNDISRegistrationGroupCommandHandler :
    BaseHandler<NDISRegistrationGroupItemResult, NDISRegistrationGroupResponse>,
    IRequestHandler<CreateNDISRegistrationGroupCommand, NDISRegistrationGroupResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<CreateNDISRegistrationGroupCommandHandler> _logger;

    public CreateNDISRegistrationGroupCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<CreateNDISRegistrationGroupCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<NDISRegistrationGroupResponse> Handle(CreateNDISRegistrationGroupCommand command, CancellationToken cancellationToken)
    {
        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                var entity = new NDISRegistrationGroupEntity
                {
                    RegistrationGroupNumber = command.Request.RegistrationGroupNumber,
                    RegistrationGroupName = command.Request.RegistrationGroupName
                };

                await uow.NDISRegistrationGroupRepository.AddAsync(entity);
                await uow.SaveChangesAsync(ct);

                return await ToResponseAsync(entity.ToItemResult());
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling CreateNDISRegistrationGroupCommand");
            return Response.Fail("An error occurred while processing the request.", NDISRegistrationGroupCommandHandlerErrorCodes.InternalError);
        }
    }
}
