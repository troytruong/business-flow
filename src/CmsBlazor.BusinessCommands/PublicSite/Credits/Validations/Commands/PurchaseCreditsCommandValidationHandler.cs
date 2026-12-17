using CmsBlazor.BusinessCommands.PublicSite.Credits.Interfaces.Commands;
using CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.Repositories.Extensions;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.Cms.Constants;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.Security.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.PublicSite.Credits.Validations.Commands;

// Paid with one of the caller's own active methods (credits can't buy credits), for a Credit variant on
// sale in the currency paid in.
public class PurchaseCreditsCommandValidationHandler : BaseCommandHandlerDataValidation<PurchaseCreditsCommand, CreditPurchaseResponse>
{
    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<ConsumerIdentityEntity> _identityContext;

    public PurchaseCreditsCommandValidationHandler(
        ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork,
        IIdentityContext<ConsumerIdentityEntity> identityContext,
        PurchaseCreditsCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
        _identityContext = identityContext;
    }

    // Only the caller's own methods -- NotFound, not Forbidden, for anybody else's.
    [CommandDataValidationMethod(1, nameof(ValidatePaymentMethodAsync))]
    private async Task<CreditPurchaseResponse> ValidatePaymentMethodAsync(CancellationToken cancellationToken)
    {
        var consumerId = _identityContext.CurrentUser.Id;
        var paymentMethod = await _unitOfWork.PaymentMethodRepository.Query
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == _command.Request.PaymentMethodId
                && p.OwnerId == consumerId
                && p.OwnerType == PartyType.Consumer, cancellationToken);
        return paymentMethod == null ? Response.Fail("Payment method not found.", CreditCommandHandlerErrorCodes.NotFound)
            : paymentMethod.Status != PaymentMethodStatus.Active ? Response.Fail("That payment method is not active.", CreditCommandHandlerErrorCodes.ValidationFailed)
            : paymentMethod.PaymentType == PaymentType.CreditPoint ? Response.Fail("Credits can't be bought with credit points. Choose another payment method.", CreditCommandHandlerErrorCodes.ValidationFailed)
            : Response.Ok();
    }

    // Priced in the currency the consumer pays in -- each currency has its own price.
    [CommandDataValidationMethod(2, nameof(ValidateOnSaleAsync))]
    private async Task<CreditPurchaseResponse> ValidateOnSaleAsync(CancellationToken cancellationToken)
        => await _unitOfWork.VariantPriceRepository.FindSellableAsync(ProductCodes.Credit, _command.Request.VariantId, _command.Request.CurrencyCode, cancellationToken)
                is { CurrencyIsInternal: false }
            ? Response.Ok()
            : Response.Fail("That credit option is not on sale in that currency right now.", CreditCommandHandlerErrorCodes.ValidationFailed);
}
