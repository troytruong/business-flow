using CmsBlazor.BusinessCommands.BackOffice.Budgets.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Security.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Budgets.CommandHandlers;

// Soft-deletes one of the CALLER's own payment methods -- the self-service twin of the admin-only
// DeletePaymentMethodCommandHandler, open to every back-office account. Anybody else's method, and
// every consumer's, answers NotFound rather than Forbidden, so its existence isn't confirmed.
public class DeleteMyPaymentMethodCommandHandler :
    BaseHandler<PaymentMethodItemResult, PaymentMethodResponse>,
    IRequestHandler<DeleteMyPaymentMethodCommand, PaymentMethodResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<BackOfficeIdentityEntity> _identityContext;
    private readonly ILogger<DeleteMyPaymentMethodCommandHandler> _logger;

    public DeleteMyPaymentMethodCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        IIdentityContext<BackOfficeIdentityEntity> identityContext,
        ILogger<DeleteMyPaymentMethodCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _identityContext = identityContext;
        _logger = logger;
    }

    public async Task<PaymentMethodResponse> Handle(DeleteMyPaymentMethodCommand command, CancellationToken cancellationToken)
    {
        try
        {
            // Inside the try: CurrentUser throws when there is no HttpContext.
            var ownerId = _identityContext.CurrentUser.Id;

            // The caller's own -- DeleteMyPaymentMethodCommandValidationHandler checked.
            var paymentMethod = await _unitOfWork.PaymentMethodRepository.Query
                .FirstAsync(p => p.Id == command.Id
                    && p.OwnerType == PartyType.BackOfficeUser
                    && p.OwnerId == ownerId, cancellationToken);

            await _unitOfWork.PaymentMethodRepository.RemoveAsync(paymentMethod);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return await ToResponseAsync(new PaymentMethodItemResult
            {
                Id = paymentMethod.Id,
                OwnerId = paymentMethod.OwnerId,
                OwnerType = paymentMethod.OwnerType.ToString(),
                PaymentType = paymentMethod.PaymentType.ToString(),
                Status = paymentMethod.Status.ToString(),
                DisplayName = paymentMethod.DisplayName,
                CreatedDate = paymentMethod.CreatedDate,
                ModifiedDate = paymentMethod.ModifiedDate
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling DeleteMyPaymentMethodCommand for {Id}", command.Id);
            return Response.Fail("An error occurred while processing the request.", TransactionCommandHandlerErrorCodes.DeletionFailed);
        }
    }
}
