using CmsBlazor.BusinessCommands.BackOffice.Consumers.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Consumers.Validations.Commands;

// The consumer exists, and its new email isn't another consumer's.
public class UpdateConsumerCommandValidationHandler : BaseCommandHandlerDataValidation<UpdateConsumerCommand, ConsumerResponse>
{
    private readonly IConsumerUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public UpdateConsumerCommandValidationHandler(
        IConsumerUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        UpdateConsumerCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateConsumerExistsAsync))]
    private async Task<ConsumerResponse> ValidateConsumerExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.ConsumerRepository.Query.AnyAsync(u => u.Id == _command.Id && !u.IsDeleted, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Consumer not found.", ConsumerCommandHandlerErrorCodes.NotFound);

    [CommandDataValidationMethod(2, nameof(ValidateEmailIsFreeAsync))]
    private async Task<ConsumerResponse> ValidateEmailIsFreeAsync(CancellationToken cancellationToken)
        => await _unitOfWork.ConsumerRepository.Query
                .AnyAsync(u => u.Email == _command.Request.Email && u.Id != _command.Id && !u.IsDeleted, cancellationToken)
            ? Response.Fail("A consumer with this email already exists.", ConsumerCommandHandlerErrorCodes.UpdateFailed)
            : Response.Ok();
}
