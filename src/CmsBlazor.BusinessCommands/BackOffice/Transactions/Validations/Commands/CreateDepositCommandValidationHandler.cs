using CmsBlazor.BusinessCommands.BackOffice.Transactions.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.Repositories.Extensions;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Constants;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Transactions.Validations.Commands;

// The recipient consumer exists, and the Credit variant is on sale in the chosen (real) currency.
// Whether the admin's budget covers it is decided by the hold itself, in the handler.
public class CreateDepositCommandValidationHandler : BaseCommandHandlerDataValidation<CreateDepositCommand, TransactionResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly IConsumerUnitOfWork<BackOfficeIdentityEntity> _consumerUnitOfWork;

    public CreateDepositCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        IConsumerUnitOfWork<BackOfficeIdentityEntity> consumerUnitOfWork,
        CreateDepositCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
        _consumerUnitOfWork = consumerUnitOfWork;
    }

    // The lookup also replaces the existence guarantee a foreign key would give -- the consumer lives in cms_consumer.
    [CommandDataValidationMethod(1, nameof(ValidateRecipientExistsAsync))]
    private async Task<TransactionResponse> ValidateRecipientExistsAsync(CancellationToken cancellationToken)
        => await _consumerUnitOfWork.ConsumerRepository.Query.AnyAsync(c => c.Id == _command.Request.ToPartyId && !c.IsDeleted, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Recipient not found.", TransactionCommandHandlerErrorCodes.NotFound);

    // A budget holds money, never credits -- and a Credit product is never priced in credits.
    [CommandDataValidationMethod(2, nameof(ValidateOnSaleAsync))]
    private async Task<TransactionResponse> ValidateOnSaleAsync(CancellationToken cancellationToken)
        => await _unitOfWork.VariantPriceRepository.FindSellableAsync(ProductCodes.Credit, _command.Request.VariantId, _command.Request.CurrencyCode, cancellationToken)
                is { CurrencyIsInternal: false }
            ? Response.Ok()
            : Response.Fail($"That credit variant is not on sale in {_command.Request.CurrencyCode.Trim().ToUpperInvariant()} right now.", TransactionCommandHandlerErrorCodes.ValidationFailed);
}
