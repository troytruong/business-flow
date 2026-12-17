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

public class GetUnitTypeByIdQueryHandler : IRequestHandler<GetUnitTypeByIdQuery, UnitTypeResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<GetUnitTypeByIdQueryHandler> _logger;

    public GetUnitTypeByIdQueryHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<GetUnitTypeByIdQueryHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<UnitTypeResponse> Handle(GetUnitTypeByIdQuery query, CancellationToken cancellationToken)
    {
        var response = new UnitTypeResponse();
        try
        {
            response.Data = await _unitOfWork.UnitTypeRepository.Query
                .AsNoTracking()
                .Where(u => u.Id == query.Id)
                .ToItemResultQueryable()
                .FirstAsync(cancellationToken); // it exists -- its validation handler checked

            return response.Ok("Operation successful.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling GetUnitTypeByIdQuery for {Id}", query.Id);
            return response.Fail("An error occurred while processing the request.", ProductQueryHandlerErrorCodes.InternalError);
        }
    }
}
