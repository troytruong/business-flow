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

public class GetCurrencyByIdQueryHandler : IRequestHandler<GetCurrencyByIdQuery, CurrencyResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<GetCurrencyByIdQueryHandler> _logger;

    public GetCurrencyByIdQueryHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<GetCurrencyByIdQueryHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<CurrencyResponse> Handle(GetCurrencyByIdQuery query, CancellationToken cancellationToken)
    {
        var response = new CurrencyResponse();
        try
        {
            response.Data = await _unitOfWork.CurrencyRepository.Query
                .AsNoTracking()
                .Where(c => c.Id == query.Id)
                .ToItemResultQueryable()
                .FirstAsync(cancellationToken); // it exists -- its validation handler checked

            return response.Ok("Operation successful.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling GetCurrencyByIdQuery for {Id}", query.Id);
            return response.Fail("An error occurred while processing the request.", ProductQueryHandlerErrorCodes.InternalError);
        }
    }
}
