using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.QueryExtensions;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.QueryHandlers;

public class GetNDISSupportCatalogueImportsQueryHandler :
    BasePaginatedHandler<NDISSupportCatalogueImportItemResult, NDISSupportCatalogueImportPaginatedResponse>,
    IRequestHandler<GetNDISSupportCatalogueImportsQuery, NDISSupportCatalogueImportPaginatedResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<GetNDISSupportCatalogueImportsQueryHandler> _logger;

    public GetNDISSupportCatalogueImportsQueryHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<GetNDISSupportCatalogueImportsQueryHandler> logger) : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<NDISSupportCatalogueImportPaginatedResponse> Handle(GetNDISSupportCatalogueImportsQuery query, CancellationToken cancellationToken)
    {
        var queryable = _unitOfWork.NDISSupportCatalogueImportRepository.Query.AsNoTracking();

        try
        {
            var totalCount = await queryable.CountAsync(cancellationToken);

            queryable = queryable.BuildQueryWithSearchCriteria(query.CriteriaRequest);
            var totalFilteredCount = await queryable.CountAsync(cancellationToken);

            queryable = queryable.ApplyOrderBy(
                query.CriteriaRequest.GetSortFieldInfoBy(query.CriteriaRequest.SortByField),
                query.CriteriaRequest.SortDirection);

            queryable = queryable.QueryByPaging(
                offset: (query.CriteriaRequest.PageNumber - 1) * query.CriteriaRequest.PageSize,
                limit: query.CriteriaRequest.PageSize);

            var items = await queryable.ToItemResultQueryable()
                                       .ToListAsync(cancellationToken);
            return await ToResponseAsync(items, totalCount, totalFilteredCount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling GetNDISSupportCatalogueImportsQuery");
            return Response.Fail("An error occurred while processing the request.", NDISSupportCatalogueImportQueryHandlerErrorCodes.InternalError);
        }
    }
}
