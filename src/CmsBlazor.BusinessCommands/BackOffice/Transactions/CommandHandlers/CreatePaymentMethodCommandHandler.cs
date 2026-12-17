using CmsBlazor.BusinessCommands.BackOffice.Transactions.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Security.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Transactions.CommandHandlers;

// New payment methods always start Active -- there is no reason to open one the owner cannot use.
// Deactivating is a later, explicit act.
//
// A method belongs to a consumer or to a back-office admin. A consumer's methods are kept as theirs
// but never fund anything -- deposits are always paid from the calling admin's funds, and consumers
// only spend credits. A BackOfficeUser method always belongs to the CALLING admin: the request's
// ConsumerId is ignored in that case, so no admin can create (and so let somebody spend) a method
// attributed to another admin.
public class CreatePaymentMethodCommandHandler :
    BaseHandler<PaymentMethodItemResult, PaymentMethodResponse>,
    IRequestHandler<CreatePaymentMethodCommand, PaymentMethodResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<BackOfficeIdentityEntity> _identityContext;
    private readonly ILogger<CreatePaymentMethodCommandHandler> _logger;

    public CreatePaymentMethodCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        IIdentityContext<BackOfficeIdentityEntity> identityContext,
        ILogger<CreatePaymentMethodCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _identityContext = identityContext;
        _logger = logger;
    }

    public async Task<PaymentMethodResponse> Handle(CreatePaymentMethodCommand command, CancellationToken cancellationToken)
    {
        // Validated before it gets here: annotations on the request, CreatePaymentMethodCommandValidationHandler.
        try
        {
            Guid ownerId;
            var ownerType = command.Request.OwnerType;

            if (ownerType == PartyType.BackOfficeUser)
            {
                // Inside the try: CurrentUser throws when there is no HttpContext.
                ownerId = _identityContext.CurrentUser.Id;
            }
            else
            {
                ownerId = command.Request.ConsumerId;
            }

            var paymentMethod = new PaymentMethodEntity
            {
                OwnerId = ownerId,
                OwnerType = ownerType,
                PaymentType = command.Request.PaymentType,
                Status = PaymentMethodStatus.Active,
                DisplayName = command.Request.DisplayName.Trim()
            };

            await _unitOfWork.PaymentMethodRepository.AddAsync(paymentMethod);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return await ToResponseAsync(new PaymentMethodItemResult
            {
                Id = paymentMethod.Id,
                OwnerId = paymentMethod.OwnerId,
                OwnerType = paymentMethod.OwnerType.ToString(),
                PaymentType = paymentMethod.PaymentType.ToString(),
                Status = paymentMethod.Status.ToString(),
                DisplayName = paymentMethod.DisplayName,
                CreatedDate = paymentMethod.CreatedDate
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling CreatePaymentMethodCommand");
            return Response.Fail("An error occurred while processing the request.", TransactionCommandHandlerErrorCodes.CreationFailed);
        }
    }
}
