using CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.Interfaces.Commands;
using CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.Security.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.Validations.Commands;

// One of the caller's own methods -- NotFound, not Forbidden, for anybody else's.
public class DeleteMyPaymentMethodCommandValidationHandler : BaseCommandHandlerDataValidation<DeleteMyPaymentMethodCommand, MyPaymentMethodResponse>
{
    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<ConsumerIdentityEntity> _identityContext;

    public DeleteMyPaymentMethodCommandValidationHandler(
        ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork,
        IIdentityContext<ConsumerIdentityEntity> identityContext,
        DeleteMyPaymentMethodCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
        _identityContext = identityContext;
    }

    [CommandDataValidationMethod(1, nameof(ValidateOwnedAsync))]
    private async Task<MyPaymentMethodResponse> ValidateOwnedAsync(CancellationToken cancellationToken)
    {
        var consumerId = _identityContext.CurrentUser.Id;
        return await _unitOfWork.PaymentMethodRepository.Query.AnyAsync(p => p.Id == _command.Id
                && p.OwnerId == consumerId
                && p.OwnerType == PartyType.Consumer, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Payment method not found.", PaymentMethodCommandHandlerErrorCodes.NotFound);
    }
}
