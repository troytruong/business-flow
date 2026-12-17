using CmsBlazor.BusinessCommands.BackOffice.Consumers.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Consumers.Validations.Commands;

// The consumer exists, and the role it's given has its seeded row.
public class SetConsumerRoleCommandValidationHandler : BaseCommandHandlerDataValidation<SetConsumerRoleCommand, ConsumerResponse>
{
    private readonly IConsumerUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<SetConsumerRoleCommandValidationHandler> _logger;

    public SetConsumerRoleCommandValidationHandler(
        IConsumerUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<SetConsumerRoleCommandValidationHandler> logger,
        SetConsumerRoleCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    [CommandDataValidationMethod(1, nameof(ValidateConsumerExistsAsync))]
    private async Task<ConsumerResponse> ValidateConsumerExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.ConsumerRepository.Query.AnyAsync(u => u.Id == _command.Id && !u.IsDeleted, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Consumer not found.", ConsumerCommandHandlerErrorCodes.NotFound);

    // An allowed role (see SetConsumerRoleRequest) with no AspNetRoles row is a broken deployment, not a bad request.
    [CommandDataValidationMethod(2, nameof(ValidateRoleIsSeededAsync))]
    private async Task<ConsumerResponse> ValidateRoleIsSeededAsync(CancellationToken cancellationToken)
    {
        if (await _unitOfWork.ConsumerRoleRepository.Query.AnyAsync(r => r.Name == _command.Request.Role, cancellationToken))
        {
            return Response.Ok();
        }

        _logger.LogError("Consumer role {Role} is allowed but has no seeded AspNetRoles row.", _command.Request.Role);
        return Response.Fail("An error occurred while processing the request.", ConsumerCommandHandlerErrorCodes.InternalError);
    }
}
