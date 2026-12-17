using CmsBlazor.BusinessCommands.BackOffice.Products.QueryExtensions;
using CmsBlazor.BusinessCommands.BackOffice.Products.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.Extensions;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.CommandHandlers;

// A product is created in one go with everything it needs to be sold: its type (fixed forever, and
// with it the unit and currency its prices are in), the attributes its variants carry, and its first
// variant -- which becomes the default -- with a value per attribute and a price. So no product is
// ever unsellable by construction.
public class CreateProductCommandHandler :
    BaseHandler<ProductItemResult, ProductResponse>,
    IRequestHandler<CreateProductCommand, ProductResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<CreateProductCommandHandler> _logger;

    public CreateProductCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<CreateProductCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    // Validated before it gets here: annotations on the request (and its first variant),
    // CreateProductCommandValidationHandler.
    public async Task<ProductResponse> Handle(CreateProductCommand command, CancellationToken cancellationToken)
    {
        var request = command.Request;
        var variant = request.Variant;
        var attributeIds = request.AttributeIds ?? [];
        try
        {
            var productId = await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                var product = new ProductEntity
                {
                    Code = request.Code.NormalizeCode(),
                    Name = request.Name.Trim(),
                    Description = (request.Description ?? string.Empty).Trim(),
                    ProductTypeId = request.ProductTypeId,
                    IsActive = true
                };
                await uow.ProductRepository.AddAsync(product);

                foreach (var attributeId in attributeIds)
                {
                    await uow.ProductAttributeRepository.AddAsync(new ProductAttributeEntity
                    {
                        ProductId = product.Id,
                        AttributeId = attributeId
                    });
                }

                var now = DateTime.UtcNow;
                await uow.ProductVariantRepository.AddWithValuesAndPricesAsync(
                    new ProductVariantEntity
                    {
                        ProductId = product.Id,
                        Code = variant.Code.NormalizeCode(),
                        Name = variant.Name.Trim(),
                        IsDefault = true,
                        IsActive = true
                    },
                    (variant.Values ?? []).Select(v => new VariantAttributeValueEntity { AttributeId = v.AttributeId, Value = v.Value.Trim() }),
                    (variant.Prices ?? []).Select(price => new VariantPriceEntity { CurrencyId = price.CurrencyId, Amount = price.Amount, EffectiveFrom = now }));
                await uow.SaveChangesAsync(ct);
                return product.Id;
            }, cancellationToken);

            return await ToResponseAsync(_unitOfWork.ProductRepository.Query.Where(p => p.Id == productId).ToItemResultQueryable(), cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling CreateProductCommand for {Code}", request.Code);
            return Response.Fail("An error occurred while processing the request.", ProductCommandHandlerErrorCodes.InternalError);
        }
    }
}
