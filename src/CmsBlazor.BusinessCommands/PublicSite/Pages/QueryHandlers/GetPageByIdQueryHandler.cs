using CmsBlazor.BusinessCommands.PublicSite.Pages.Interfaces.Queries;
using CmsBlazor.BusinessCommands.PublicSite.Pages.Models.Responses;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using CmsBlazor.BusinessCommands.PublicSite.Pages.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.PublicSite.Pages.Models.Enums;
using Microsoft.Extensions.Logging;
using CmsBlazor.BusinessCommands.PublicSite.Pages.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;

namespace CmsBlazor.BusinessCommands.PublicSite.Pages.QueryHandlers;

public class GetPageByIdQueryHandler : 
BaseHandler<PageItemResult, PageResponse>,
 IRequestHandler<GetPageByIdQuery, PageResponse>
{
    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;
    private readonly ILogger<GetPageByIdQueryHandler> _logger;


    public GetPageByIdQueryHandler(IServiceProvider serviceProvider, ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork, ILogger<GetPageByIdQueryHandler> logger) : base(serviceProvider)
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
