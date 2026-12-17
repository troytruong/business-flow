using CmsBlazor.BusinessCommands.BackOffice.Transactions.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Enums;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Transactions.Validations.Commands;

// A consumer's method needs that consumer to exist. (A BackOfficeUser method is always the CALLING
// admin's -- the handler ignores any id supplied.)
public class CreatePaymentMethodCommandValidationHandler : BaseCommandHandlerDataValidation<CreatePaymentMethodCommand, PaymentMethodResponse>
{
    private readonly IConsumerUnitOfWork<BackOfficeIdentityEntity> _consumerUnitOfWork;

    public CreatePaymentMethodCommandValidationHandler(
        IConsumerUnitOfWork<BackOfficeIdentityEntity> consumerUnitOfWork,
        CreatePaymentMethodCommand command)
        : base(command)
    {
        _consumerUnitOfWork = consumerUnitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateConsumerExistsAsync))]
    private async Task<PaymentMethodResponse> ValidateConsumerExistsAsync(CancellationToken cancellationToken)
        => _command.Request.OwnerType == PartyType.BackOfficeUser
            || await _consumerUnitOfWork.ConsumerRepository.Query.AnyAsync(c => c.Id == _command.Request.ConsumerId && !c.IsDeleted, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Consumer not found.", TransactionCommandHandlerErrorCodes.NotFound);
}
