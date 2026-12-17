using CmsBlazor.BusinessCommands.BackOffice.Transactions.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.Security.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Transactions.Validations.Commands;

// It exists -- and an admin's method only for that admin: NotFound, not Forbidden, so another admin's
// isn't confirmed to exist. A consumer's method is any admin's to manage.
public class DeletePaymentMethodCommandValidationHandler : BaseCommandHandlerDataValidation<DeletePaymentMethodCommand, PaymentMethodResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<BackOfficeIdentityEntity> _identityContext;

    public DeletePaymentMethodCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        IIdentityContext<BackOfficeIdentityEntity> identityContext,
        DeletePaymentMethodCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
        _identityContext = identityContext;
    }

    [CommandDataValidationMethod(1, nameof(ValidateManageableAsync))]
    private async Task<PaymentMethodResponse> ValidateManageableAsync(CancellationToken cancellationToken)
    {
        var method = await _unitOfWork.PaymentMethodRepository.Query
            .AsNoTracking()
            .Where(p => p.Id == _command.Id)
            .Select(p => new { p.OwnerType, p.OwnerId })
            .FirstOrDefaultAsync(cancellationToken);
        return method == null || (method.OwnerType == PartyType.BackOfficeUser && method.OwnerId != _identityContext.CurrentUser.Id)
            ? Response.Fail("Payment method not found.", TransactionCommandHandlerErrorCodes.NotFound)
            : Response.Ok();
    }
}
