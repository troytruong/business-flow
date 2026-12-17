using CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.Interfaces.Commands;
using CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.Models.Responses;
using CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.Models.Responses.DTOs.Transformations;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.CommandHandlers;

// Soft-deletes one of the calling consumer's own methods; transactions it already paid keep pointing
// at it. Anybody else's method answers NotFound, never Forbidden, so its existence isn't confirmed.
public class DeleteMyPaymentMethodCommandHandler : IRequestHandler<DeleteMyPaymentMethodCommand, MyPaymentMethodResponse>
{
    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;
    private readonly ILogger<DeleteMyPaymentMethodCommandHandler> _logger;

    public DeleteMyPaymentMethodCommandHandler(
        ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork,
        ILogger<DeleteMyPaymentMethodCommandHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<MyPaymentMethodResponse> Handle(DeleteMyPaymentMethodCommand command, CancellationToken cancellationToken)
    {
        var response = new MyPaymentMethodResponse();
        try
        {
            // The caller's own -- DeleteMyPaymentMethodCommandValidationHandler checked.
            var paymentMethod = await _unitOfWork.PaymentMethodRepository.Query.FirstAsync(p => p.Id == command.Id, cancellationToken);

            await _unitOfWork.PaymentMethodRepository.RemoveAsync(paymentMethod);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            response.Data = paymentMethod.ToMyItemResult();
            return response.Ok("Operation successful.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling DeleteMyPaymentMethodCommand for {Id}", command.Id);
            return response.Fail("An error occurred while processing the request.", PaymentMethodCommandHandlerErrorCodes.InternalError);
        }
    }
}
