using CmsBlazor.BusinessCommands.BackOffice.Users.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Security.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Users.CommandHandlers;

public class UpdateUserCommandHandler :
    BaseHandler<UserItemResult, UserResponse>,
    IRequestHandler<UpdateUserCommand, UserResponse>
{
    private readonly IBackOfficeUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<BackOfficeIdentityEntity> _userIdentityContext;
    private readonly ILogger<UpdateUserCommandHandler> _logger;

    public UpdateUserCommandHandler(
        IServiceProvider serviceProvider,
        IBackOfficeUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        IIdentityContext<BackOfficeIdentityEntity> userIdentityContext,
        ILogger<UpdateUserCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _userIdentityContext = userIdentityContext;
        _logger = logger;
    }

    public async Task<UserResponse> Handle(UpdateUserCommand command, CancellationToken cancellationToken)
    {
        // It exists, and the email is free -- UpdateUserCommandValidationHandler checked.
        var user = await _unitOfWork.BackOfficeUserRepository.Query
            .Include(u => u.Roles)
            .FirstAsync(u => u.Id == command.Id, cancellationToken);

        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                user.FullName = command.Request.FullName;
                user.Email = command.Request.Email;
                user.NormalizedEmail = command.Request.Email.ToUpperInvariant();

                await uow.SaveChangesAsync(ct);

                return await ToResponseAsync(user.ToItemResult());
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling UpdateUserCommand for {UserId}", command.Id);
            return Response.Fail("An error occurred while processing the request.", UserCommandHandlerErrorCodes.InternalError);
        }
    }
}
