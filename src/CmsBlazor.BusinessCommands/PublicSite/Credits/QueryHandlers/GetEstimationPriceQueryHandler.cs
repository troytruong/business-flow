using CmsBlazor.BusinessCommands.PublicSite.Credits.Interfaces.Queries;
using CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Responses;
using CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Responses.DTOs;
using CmsBlazor.DataExecutionQueries.Repositories.Extensions;
using CmsBlazor.Database.Cms.Constants;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.PublicSite.Credits.QueryHandlers;

// What creating one estimation costs right now. The SAME rule StoreEstimationCommandHandler charges
// by (CatalogueExtensions.FindSellableAsync): the Estimation product's default variant's current
// price per Each, in credits. 404 means estimations can't be created at the moment.
public class GetEstimationPriceQueryHandler : IRequestHandler<GetEstimationPriceQuery, EstimationPriceResponse>
{
    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;
    private readonly ILogger<GetEstimationPriceQueryHandler> _logger;

    public GetEstimationPriceQueryHandler(ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork, ILogger<GetEstimationPriceQueryHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<EstimationPriceResponse> Handle(GetEstimationPriceQuery query, CancellationToken cancellationToken)
    {
        var response = new EstimationPriceResponse();
        try
        {
            var sellable = await _unitOfWork.VariantPriceRepository.FindSellableAsync(ProductCodes.Estimation, null, CurrencyCodes.Credit, cancellationToken);

            if (sellable is not { CurrencyIsInternal: true })
            {
                return response.Fail("Estimations are not available right now.", CreditQueryHandlerErrorCodes.NotFound);
            }

            response.Data = new EstimationPriceItemResult
            {
                ProductId = sellable.ProductId,
                Name = sellable.ProductName,
                VariantId = sellable.VariantId,
                VariantName = sellable.VariantName,
                Amount = sellable.UnitPrice,
                CurrencyCode = sellable.CurrencyCode,
                UnitTypeCode = sellable.UnitTypeCode,
                UnitTypeName = sellable.UnitTypeName
            };
            return response.Ok("Operation successful.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling GetEstimationPriceQuery");
            return response.Fail("An error occurred while processing the request.", CreditQueryHandlerErrorCodes.InternalError);
        }
    }
}
