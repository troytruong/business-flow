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

public class GetProductByIdQueryHandler : IRequestHandler<GetProductByIdQuery, ProductResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<GetProductByIdQueryHandler> _logger;

    public GetProductByIdQueryHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<GetProductByIdQueryHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<ProductResponse> Handle(GetProductByIdQuery query, CancellationToken cancellationToken)
    {
        var response = new ProductResponse();
        try
        {
            response.Data = await _unitOfWork.ProductRepository.Query.Where(p => p.Id == query.Id).ToItemResultQueryable().FirstAsync(cancellationToken); // it exists -- its validation handler checked

            return response.Ok("Operation successful.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling GetProductByIdQuery for {Id}", query.Id);
            return response.Fail("An error occurred while processing the request.", ProductQueryHandlerErrorCodes.InternalError);
        }
    }
}
