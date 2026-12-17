using CmsBlazor.BusinessCommands.BackOffice.Transactions.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Transactions.CommandHandlers;

// Soft delete (RemoveAsync), never a hard one -- settled TransactionPaymentEntity rows keep
// pointing here, and "paid by card ending 4242" has to stay readable after the card is gone. The
// FK from TransactionPayments is Restrict for the same reason.
//
// An admin-owned method may only be deleted by its owner, symmetric with the deposit rule that only
// its owner may spend it. Without that, "you can only spend your own method" would sit next to
// "anyone can delete yours".
public class DeletePaymentMethodCommandHandler :
    BaseHandler<PaymentMethodItemResult, PaymentMethodResponse>,
    IRequestHandler<DeletePaymentMethodCommand, PaymentMethodResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<DeletePaymentMethodCommandHandler> _logger;

    public DeletePaymentMethodCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<DeletePaymentMethodCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<PaymentMethodResponse> Handle(DeletePaymentMethodCommand command, CancellationToken cancellationToken)
    {
        try
        {
            // It exists and the caller may manage it -- DeletePaymentMethodCommandValidationHandler checked.
            var paymentMethod = await _unitOfWork.PaymentMethodRepository.Query.FirstAsync(p => p.Id == command.Id, cancellationToken);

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
            _logger.LogError(ex, "Error occurred while handling DeletePaymentMethodCommand for {Id}", command.Id);
            return Response.Fail("An error occurred while processing the request.", TransactionCommandHandlerErrorCodes.DeletionFailed);
        }
    }
}
