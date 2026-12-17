using CmsBlazor.BusinessCommands.BackOffice.Consumers.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Consumers.Validations.Commands;

// The consumer exists.
public class ResetConsumerPasswordCommandValidationHandler : BaseCommandHandlerDataValidation<ResetConsumerPasswordCommand, ConsumerResponse>
{
    private readonly IConsumerUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public ResetConsumerPasswordCommandValidationHandler(
        IConsumerUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ResetConsumerPasswordCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateConsumerExistsAsync))]
    private async Task<ConsumerResponse> ValidateConsumerExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.ConsumerRepository.Query.AnyAsync(u => u.Id == _command.Id && !u.IsDeleted, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Consumer not found.", ConsumerCommandHandlerErrorCodes.NotFound);
}
