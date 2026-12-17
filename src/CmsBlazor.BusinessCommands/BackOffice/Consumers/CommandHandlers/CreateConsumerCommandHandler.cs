using CmsBlazor.BusinessCommands.BackOffice.Consumers.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.PublicSite.Security.Enums;
using CmsBlazor.Security.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Consumers.CommandHandlers;

public class CreateConsumerCommandHandler :
    BaseHandler<ConsumerItemResult, ConsumerResponse>,
    IRequestHandler<CreateConsumerCommand, ConsumerResponse>
{
    private readonly IConsumerUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<BackOfficeIdentityEntity> _userIdentityContext;
    private readonly IPasswordHasher<ConsumerIdentityEntity> _passwordHasher;
    private readonly ILogger<CreateConsumerCommandHandler> _logger;

    public CreateConsumerCommandHandler(
        IServiceProvider serviceProvider,
        IConsumerUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        IIdentityContext<BackOfficeIdentityEntity> userIdentityContext,
        IPasswordHasher<ConsumerIdentityEntity> passwordHasher,
        ILogger<CreateConsumerCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _userIdentityContext = userIdentityContext;
        _passwordHasher = passwordHasher;
        _logger = logger;
    }

    public async Task<ConsumerResponse> Handle(CreateConsumerCommand command, CancellationToken cancellationToken)
    {
        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                var consumer = new ConsumerIdentityEntity
                {
                    Id = Guid.NewGuid(),
                    ClientId = await uow.ConsumerRepository.GenerateNextConsumerClientIdAsync(ct),
                    UserName = command.Request.UserName,
                    NormalizedUserName = command.Request.UserName.ToUpperInvariant(),
                    Email = command.Request.Email,
                    NormalizedEmail = command.Request.Email.ToUpperInvariant(),
                    FullName = command.Request.FullName,
                    SecurityStamp = Guid.NewGuid().ToString()
                };
                consumer.PasswordHash = _passwordHasher.HashPassword(consumer, command.Request.Password);

                // Every consumer starts out an NDISParticipant -- same as self-registration.
                var participantRole = await uow.ConsumerRoleRepository.Query
                    .FirstOrDefaultAsync(r => r.Name == ConsumerRoles.NDISParticipant.ToString(), ct);
                if (participantRole != null)
                {
                    consumer.Roles.Add(participantRole);
                }

                await uow.ConsumerRepository.AddAsync(consumer);
                await uow.SaveChangesAsync(ct);

                return await ToResponseAsync(consumer.ToItemResult());
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling CreateConsumerCommand");
            return Response.Fail("An error occurred while processing the request.", ConsumerCommandHandlerErrorCodes.InternalError);
        }
    }
}
