using CmsBlazor.BusinessCommands.BackOffice.Products.QueryExtensions;
using CmsBlazor.BusinessCommands.BackOffice.Products.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.Extensions;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.Cms.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.CommandHandlers;

// A further variant of an existing product: a value for every one of the product's attributes
// (decision 11), values that differ from every sibling's (decision 12), a code unique within the
// product, and optionally an opening price and the default flag.
public class CreateVariantCommandHandler :
    BaseHandler<ProductItemResult, ProductResponse>,
    IRequestHandler<CreateVariantCommand, ProductResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<CreateVariantCommandHandler> _logger;

    public CreateVariantCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<CreateVariantCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    // Validated before it gets here: annotations on the request, CreateVariantCommandValidationHandler.
    public async Task<ProductResponse> Handle(CreateVariantCommand command, CancellationToken cancellationToken)
    {
        var request = command.Request;
        try
        {
            await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                if (request.IsDefault)
                {
                    await uow.ProductVariantRepository.ClearDefaultAsync(command.ProductId, ct);
                }

                var now = DateTime.UtcNow;
                await uow.ProductVariantRepository.AddWithValuesAndPricesAsync(
                    new ProductVariantEntity
                    {
                        ProductId = command.ProductId,
                        Code = request.Code.NormalizeCode(),
                        Name = request.Name.Trim(),
                        IsDefault = request.IsDefault,
                        IsActive = true
                    },
                    (request.Values ?? []).Select(v => new VariantAttributeValueEntity { AttributeId = v.AttributeId, Value = v.Value.Trim() }),
                    (request.Prices ?? []).Select(price => new VariantPriceEntity { CurrencyId = price.CurrencyId, Amount = price.Amount, EffectiveFrom = now }));
                await uow.SaveChangesAsync(ct);
            }, cancellationToken);

            return await ToResponseAsync(_unitOfWork.ProductRepository.Query.Where(p => p.Id == command.ProductId).ToItemResultQueryable(), cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling CreateVariantCommand for product {ProductId}", command.ProductId);
            return Response.Fail("An error occurred while processing the request.", ProductCommandHandlerErrorCodes.InternalError);
        }
    }
}
