using CmsBlazor.BusinessCommands.BackOffice.Products.QueryExtensions;
using CmsBlazor.BusinessCommands.BackOffice.Products.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Responses;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.QueryHandlers;

public class GetProductTypeByIdQueryHandler : IRequestHandler<GetProductTypeByIdQuery, ProductTypeResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<GetProductTypeByIdQueryHandler> _logger;

    public GetProductTypeByIdQueryHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<GetProductTypeByIdQueryHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<ProductTypeResponse> Handle(GetProductTypeByIdQuery query, CancellationToken cancellationToken)
    {
        var response = new ProductTypeResponse();
        try
        {
            response.Data = await _unitOfWork.ProductTypeRepository.Query.Where(t => t.Id == query.Id).ToItemResultQueryable(_unitOfWork.ProductRepository.Query).FirstAsync(cancellationToken); // it exists -- its validation handler checked

            return response.Ok("Operation successful.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling GetProductTypeByIdQuery for {Id}", query.Id);
            return response.Fail("An error occurred while processing the request.", ProductQueryHandlerErrorCodes.InternalError);
        }
    }
}
