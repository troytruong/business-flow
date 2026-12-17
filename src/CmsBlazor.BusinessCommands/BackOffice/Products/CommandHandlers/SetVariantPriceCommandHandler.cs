using CmsBlazor.BusinessCommands.BackOffice.Products.QueryExtensions;
using CmsBlazor.BusinessCommands.BackOffice.Products.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.CommandHandlers;

// A variant's new price IN ONE CURRENCY, per one of the type's unit. Each currency has its own price
// and history -- nothing converts between them -- so this touches only that currency's prices, and a
// currency the variant had no price in starts being on sale in it. Prices are never edited in place:
// the current price in that currency (if any) is closed and the new one opened, in one transaction,
// so the history reads on its own and there is never a moment with two current prices in one
// currency (a partial unique index backs that up).
// Transactions keep their own copy of the price they paid, so this never rewrites the past.
public class SetVariantPriceCommandHandler :
    BaseHandler<ProductItemResult, ProductResponse>,
    IRequestHandler<SetVariantPriceCommand, ProductResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<SetVariantPriceCommandHandler> _logger;

    public SetVariantPriceCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<SetVariantPriceCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    // Validated before it gets here: annotations on the request, SetVariantPriceCommandValidationHandler.
    public async Task<ProductResponse> Handle(SetVariantPriceCommand command, CancellationToken cancellationToken)
    {
        var request = command.Request;
        try
        {
            await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                var now = DateTime.UtcNow;

                // Closed and SAVED before the new row is written, so the partial unique index never
                // sees two current prices.
                var current = await uow.VariantPriceRepository.Query
                    .FirstOrDefaultAsync(p => p.VariantId == command.VariantId && p.CurrencyId == request.CurrencyId && p.EffectiveTo == null, ct);
                if (current != null)
                {
                    current.EffectiveTo = now;
                    await uow.SaveChangesAsync(ct);
                }

                await uow.VariantPriceRepository.AddAsync(new VariantPriceEntity
                {
                    VariantId = command.VariantId,
                    CurrencyId = request.CurrencyId,
                    Amount = request.Amount,
                    EffectiveFrom = now,
                    EffectiveTo = null
                });
                await uow.SaveChangesAsync(ct);
            }, cancellationToken);

            return await ToResponseAsync(_unitOfWork.ProductRepository.Query.Where(p => p.Id == command.ProductId).ToItemResultQueryable(), cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling SetVariantPriceCommand for variant {VariantId}", command.VariantId);
            return Response.Fail("An error occurred while processing the request.", ProductCommandHandlerErrorCodes.InternalError);
        }
    }
}
