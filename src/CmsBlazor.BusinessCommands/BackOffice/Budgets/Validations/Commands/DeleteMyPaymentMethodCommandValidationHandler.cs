using CmsBlazor.BusinessCommands.BackOffice.Budgets.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.Security.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Budgets.Validations.Commands;

// It's one of the caller's own payment methods -- NotFound, not Forbidden, for anybody else's.
public class DeleteMyPaymentMethodCommandValidationHandler : BaseCommandHandlerDataValidation<DeleteMyPaymentMethodCommand, PaymentMethodResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<BackOfficeIdentityEntity> _identityContext;

    public DeleteMyPaymentMethodCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        IIdentityContext<BackOfficeIdentityEntity> identityContext,
        DeleteMyPaymentMethodCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
        _identityContext = identityContext;
    }

    [CommandDataValidationMethod(1, nameof(ValidateOwnPaymentMethodAsync))]
    private async Task<PaymentMethodResponse> ValidateOwnPaymentMethodAsync(CancellationToken cancellationToken)
    {
        var ownerId = _identityContext.CurrentUser.Id;
        return await _unitOfWork.PaymentMethodRepository.Query
                .AnyAsync(p => p.Id == _command.Id && p.OwnerType == PartyType.BackOfficeUser && p.OwnerId == ownerId, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Payment method not found.", TransactionCommandHandlerErrorCodes.NotFound);
    }
}
