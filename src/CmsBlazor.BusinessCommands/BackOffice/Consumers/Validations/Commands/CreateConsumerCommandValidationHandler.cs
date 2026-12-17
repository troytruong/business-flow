using CmsBlazor.BusinessCommands.BackOffice.Consumers.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Consumers.Validations.Commands;

// A new consumer's email is free.
public class CreateConsumerCommandValidationHandler : BaseCommandHandlerDataValidation<CreateConsumerCommand, ConsumerResponse>
{
    private readonly IConsumerUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public CreateConsumerCommandValidationHandler(
        IConsumerUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        CreateConsumerCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateEmailIsFreeAsync))]
    private async Task<ConsumerResponse> ValidateEmailIsFreeAsync(CancellationToken cancellationToken)
        => await _unitOfWork.ConsumerRepository.Query.AnyAsync(u => u.Email == _command.Request.Email && !u.IsDeleted, cancellationToken)
            ? Response.Fail("A consumer with this email already exists.", ConsumerCommandHandlerErrorCodes.CreationFailed)
            : Response.Ok();
}
