using CmsBlazor.BusinessCommands.BackOffice.Pages.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Responses;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Enums;
using Microsoft.Extensions.Logging;
using CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;

namespace CmsBlazor.BusinessCommands.BackOffice.Pages.QueryHandlers;

public class GetPageByIdQueryHandler : 
BaseHandler<PageItemResult, PageResponse>,
 IRequestHandler<GetPageByIdQuery, PageResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<GetPageByIdQueryHandler> _logger;


    public GetPageByIdQueryHandler(IServiceProvider serviceProvider, ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork, ILogger<GetPageByIdQueryHandler> logger) : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<PageResponse> Handle(GetPageByIdQuery query, CancellationToken cancellationToken)
    {
        try
        {
            var queryable = _unitOfWork.PageRepository
                .Query
                .AsNoTracking()
                .QueryById(query.Id);


            return await ToResponseAsync(queryable.ToItemResultQueryable(), cancellationToken);
        }
        catch(Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling GetPageByIdQuery: {Id}", query.Id);
            return Response.Fail("An error occurred while processing the request.", PageQueryHandlerErrorCodes.InternalError);
        }
    }
}
