using CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.Interfaces.Commands;
using CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.Models.Responses;
using CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.Models.Responses.DTOs.Transformations;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Security.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.CommandHandlers;

// Always owned by the calling consumer, and always starts Active. Credit points can't pay for
// credits, which is the only thing a consumer pays for with a method, so that type is refused.
public class CreateMyPaymentMethodCommandHandler : IRequestHandler<CreateMyPaymentMethodCommand, MyPaymentMethodResponse>
{
    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<ConsumerIdentityEntity> _identityContext;
    private readonly ILogger<CreateMyPaymentMethodCommandHandler> _logger;

    public CreateMyPaymentMethodCommandHandler(
        ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork,
        IIdentityContext<ConsumerIdentityEntity> identityContext,
        ILogger<CreateMyPaymentMethodCommandHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _identityContext = identityContext;
        _logger = logger;
    }

    public async Task<MyPaymentMethodResponse> Handle(CreateMyPaymentMethodCommand command, CancellationToken cancellationToken)
    {
        var response = new MyPaymentMethodResponse();
        // Validated before it gets here: annotations on the request.
        var request = command.Request;

        try
        {
            // Inside the try: CurrentUser throws when there is no HttpContext.
            var consumerId = _identityContext.CurrentUser.Id;

            var paymentMethod = new PaymentMethodEntity
            {
                OwnerId = consumerId,
                OwnerType = PartyType.Consumer,
                PaymentType = request.PaymentType,
                Status = PaymentMethodStatus.Active,
                DisplayName = request.DisplayName.Trim()
            };
            await _unitOfWork.PaymentMethodRepository.AddAsync(paymentMethod);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            response.Data = paymentMethod.ToMyItemResult();
            return response.Ok("Operation successful.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling CreateMyPaymentMethodCommand");
            return response.Fail("An error occurred while processing the request.", PaymentMethodCommandHandlerErrorCodes.InternalError);
        }
    }
}
