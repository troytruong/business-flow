using CmsBlazor.BusinessCommands.BackOffice.Products.QueryExtensions;
using CmsBlazor.BusinessCommands.BackOffice.Products.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.CommandHandlers;

// Stops selling a variant in ONE currency: its current price there is closed (EffectiveTo) with no
// new one, so the row stays in the history and the variant stays on sale in its other currencies.
// Setting a price in that currency again puts it back on sale. Transactions already made keep their
// own copy of what they paid, so this never rewrites the past.
public class RemoveVariantPriceCommandHandler :
    BaseHandler<ProductItemResult, ProductResponse>,
    IRequestHandler<RemoveVariantPriceCommand, ProductResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<RemoveVariantPriceCommandHandler> _logger;

    public RemoveVariantPriceCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<RemoveVariantPriceCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    // Validated before it gets here: RemoveVariantPriceCommandValidationHandler.
    public async Task<ProductResponse> Handle(RemoveVariantPriceCommand command, CancellationToken cancellationToken)
    {
        try
        {
            var current = await _unitOfWork.VariantPriceRepository.Query
                .FirstAsync(p => p.VariantId == command.VariantId && p.CurrencyId == command.CurrencyId && p.EffectiveTo == null, cancellationToken);
            current.EffectiveTo = DateTime.UtcNow;
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return await ToResponseAsync(_unitOfWork.ProductRepository.Query.Where(p => p.Id == command.ProductId).ToItemResultQueryable(), cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling RemoveVariantPriceCommand for variant {VariantId}", command.VariantId);
            return Response.Fail("An error occurred while processing the request.", ProductCommandHandlerErrorCodes.InternalError);
        }
    }
}
