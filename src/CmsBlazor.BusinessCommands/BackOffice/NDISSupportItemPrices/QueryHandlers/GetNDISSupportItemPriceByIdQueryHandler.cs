using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.QueryHandlers;

public class GetNDISSupportItemPriceByIdQueryHandler :
    BaseHandler<NDISSupportItemPriceItemResult, NDISSupportItemPriceResponse>,
    IRequestHandler<GetNDISSupportItemPriceByIdQuery, NDISSupportItemPriceResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<GetNDISSupportItemPriceByIdQueryHandler> _logger;

    public GetNDISSupportItemPriceByIdQueryHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<GetNDISSupportItemPriceByIdQueryHandler> logger) : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<NDISSupportItemPriceResponse> Handle(GetNDISSupportItemPriceByIdQuery query, CancellationToken cancellationToken)
    {
        try
        {
            var entity = await _unitOfWork.NDISSupportItemPriceRepository.Query
                .AsNoTracking()
                .QueryById(query.Id)
                .FirstAsync(cancellationToken); // it exists -- its validation handler checked

            return await ToResponseAsync(entity.ToItemResult());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling GetNDISSupportItemPriceByIdQuery for {Id}", query.Id);
            return Response.Fail("An error occurred while processing the request.", NDISSupportItemPriceQueryHandlerErrorCodes.InternalError);
        }
    }
}
