using CmsBlazor.BusinessCommands.PublicSite.Credits.Interfaces.Queries;
using CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Responses;
using CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Responses.DTOs;
using CmsBlazor.Database.Cms.Constants;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.PublicSite.Credits.QueryHandlers;

// The Credit product's variants a consumer can buy right now, each with its price in EVERY currency
// it's on sale in -- the same "on sale" rule PurchaseCreditsCommandHandler sells by
// (CatalogueExtensions.FindSellableAsync): the variant, product, type and its unit, and that currency
// all active, and a current price in it (per the type's unit -- Point). The consumer picks the
// currency they pay in. 404 when nothing is on sale in any currency.
public class GetCreditOfferQueryHandler : IRequestHandler<GetCreditOfferQuery, CreditOfferResponse>
{
    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;
    private readonly ILogger<GetCreditOfferQueryHandler> _logger;

    public GetCreditOfferQueryHandler(ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork, ILogger<GetCreditOfferQueryHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<CreditOfferResponse> Handle(GetCreditOfferQuery query, CancellationToken cancellationToken)
    {
        var response = new CreditOfferResponse();
        try
        {
            var prices = await _unitOfWork.VariantPriceRepository.Query
                .AsNoTracking()
                .Where(p => p.EffectiveTo == null
                    && p.Currency.IsActive && !p.Currency.IsInternal
                    && p.Variant.IsActive
                    && p.Variant.Product.Code == ProductCodes.Credit && p.Variant.Product.IsActive
                    && p.Variant.Product.ProductType.IsActive
                    && p.Variant.Product.ProductType.UnitType.IsActive)
                .OrderByDescending(p => p.Variant.IsDefault)
                .ThenBy(p => p.Variant.Code)
                .ThenBy(p => p.Currency.Code)
                .Select(p => new
                {
                    p.Variant.ProductId,
                    ProductName = p.Variant.Product.Name,
                    p.Variant.Product.Description,
                    UnitTypeCode = p.Variant.Product.ProductType.UnitType.Code,
                    UnitTypeName = p.Variant.Product.ProductType.UnitType.Name,
                    p.VariantId,
                    VariantCode = p.Variant.Code,
                    VariantName = p.Variant.Name,
                    p.Variant.IsDefault,
                    CurrencyCode = p.Currency.Code,
                    CurrencySymbol = p.Currency.Symbol,
                    CurrencyDecimalPlaces = p.Currency.DecimalPlaces,
                    p.Amount
                })
                .ToListAsync(cancellationToken);

            if (prices.Count == 0)
            {
                return response.Fail("Credits are not on sale right now.", CreditQueryHandlerErrorCodes.NotFound);
            }

            var variantIds = prices.Select(p => p.VariantId).Distinct().ToList();
            var values = await _unitOfWork.VariantAttributeValueRepository.Query
                .AsNoTracking()
                .Where(v => variantIds.Contains(v.VariantId))
                .OrderBy(v => v.Attribute.Code)
                .Select(v => new { v.VariantId, v.Attribute.Code, v.Attribute.Name, v.Value })
                .ToListAsync(cancellationToken);

            var first = prices[0];
            response.Data = new CreditOfferItemResult
            {
                ProductId = first.ProductId,
                Name = first.ProductName,
                Description = first.Description,
                UnitTypeCode = first.UnitTypeCode,
                UnitTypeName = first.UnitTypeName,
                // Already in variant order (default first); GroupBy keeps the first occurrence's order.
                Variants = prices
                    .GroupBy(p => p.VariantId)
                    .Select(g => new CreditOfferVariantItemResult
                    {
                        VariantId = g.Key,
                        Code = g.First().VariantCode,
                        Name = g.First().VariantName,
                        IsDefault = g.First().IsDefault,
                        Prices = g
                            .Select(p => new CreditOfferPriceItemResult
                            {
                                CurrencyCode = p.CurrencyCode,
                                CurrencySymbol = p.CurrencySymbol,
                                CurrencyDecimalPlaces = p.CurrencyDecimalPlaces,
                                UnitPrice = p.Amount
                            })
                            .ToList(),
                        Attributes = values
                            .Where(v => v.VariantId == g.Key)
                            .Select(v => new CreditOfferAttributeItemResult { Code = v.Code, Name = v.Name, Value = v.Value })
                            .ToList()
                    })
                    .ToList()
            };
            return response.Ok("Operation successful.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling GetCreditOfferQuery");
            return response.Fail("An error occurred while processing the request.", CreditQueryHandlerErrorCodes.InternalError);
        }
    }
}
