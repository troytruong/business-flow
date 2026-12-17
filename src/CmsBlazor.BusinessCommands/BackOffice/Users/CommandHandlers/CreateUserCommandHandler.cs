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
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Users.CommandHandlers;

public class CreateUserCommandHandler :
    BaseHandler<UserItemResult, UserResponse>,
    IRequestHandler<CreateUserCommand, UserResponse>
{
    private readonly IBackOfficeUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<BackOfficeIdentityEntity> _userIdentityContext;
    private readonly IPasswordHasher<BackOfficeIdentityEntity> _passwordHasher;
    private readonly ILogger<CreateUserCommandHandler> _logger;

    public CreateUserCommandHandler(
        IServiceProvider serviceProvider,
        IBackOfficeUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        IIdentityContext<BackOfficeIdentityEntity> userIdentityContext,
        IPasswordHasher<BackOfficeIdentityEntity> passwordHasher,
        ILogger<CreateUserCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _userIdentityContext = userIdentityContext;
        _passwordHasher = passwordHasher;
        _logger = logger;
    }

    public async Task<UserResponse> Handle(CreateUserCommand command, CancellationToken cancellationToken)
    {
        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                var user = new BackOfficeIdentityEntity
                {
                    Id = Guid.NewGuid(),
                    UserName = command.Request.UserName,
                    NormalizedUserName = command.Request.UserName.ToUpperInvariant(),
                    Email = command.Request.Email,
                    NormalizedEmail = command.Request.Email.ToUpperInvariant(),
                    FullName = command.Request.FullName,
                    SecurityStamp = Guid.NewGuid().ToString()
                };
                user.PasswordHash = _passwordHasher.HashPassword(user, command.Request.Password);

                await uow.BackOfficeUserRepository.AddAsync(user);

                if (command.Request.Roles?.Count > 0)
                {
                    // All of them exist -- CreateUserCommandValidationHandler checked. NormalizedName
                    // is upper-case; the request sends natural-cased names.
                    var requestedNormalizedRoles = command.Request.Roles
                        .Select(r => r.ToUpperInvariant())
                        .ToList();

                    var roles = await uow.BackOfficeRoleRepository.Query
                        .Where(r => requestedNormalizedRoles.Contains(r.NormalizedName))
                        .ToListAsync(ct);

                    foreach (var role in roles)
                    {
                        user.Roles.Add(role);
                    }
                }

                await uow.SaveChangesAsync(ct);
                
                return await ToResponseAsync(user.ToItemResult());
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling CreateUserCommand");
            return Response.Fail("An error occurred while processing the request.", UserCommandHandlerErrorCodes.InternalError);
        }
    }
}

