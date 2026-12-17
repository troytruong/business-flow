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

public class GetAttributeByIdQueryHandler : IRequestHandler<GetAttributeByIdQuery, AttributeResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<GetAttributeByIdQueryHandler> _logger;

    public GetAttributeByIdQueryHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<GetAttributeByIdQueryHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<AttributeResponse> Handle(GetAttributeByIdQuery query, CancellationToken cancellationToken)
    {
        var response = new AttributeResponse();
        try
        {
            response.Data = await _unitOfWork.AttributeRepository.Query
                .AsNoTracking()
                .Where(a => a.Id == query.Id)
                .ToItemResultQueryable()
                .FirstAsync(cancellationToken); // it exists -- its validation handler checked

            return response.Ok("Operation successful.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling GetAttributeByIdQuery for {Id}", query.Id);
            return response.Fail("An error occurred while processing the request.", ProductQueryHandlerErrorCodes.InternalError);
        }
    }
}
