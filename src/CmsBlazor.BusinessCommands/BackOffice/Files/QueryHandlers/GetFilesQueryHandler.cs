using CmsBlazor.BusinessCommands.BackOffice.Files.QueryExtensions;
using CmsBlazor.BusinessCommands.BackOffice.Files.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Files.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Files.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Files.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.Files.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Files.QueryHandlers;

public class GetFilesQueryHandler :
    BasePaginatedHandler<FileItemResult, FilePaginatedResponse>,
    IRequestHandler<GetFilesQuery, FilePaginatedResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<GetFilesQueryHandler> _logger;

    public GetFilesQueryHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<GetFilesQueryHandler> logger) : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<FilePaginatedResponse> Handle(GetFilesQuery query, CancellationToken cancellationToken)
    {
        var queryable = _unitOfWork.FileRepository.Query.AsNoTracking();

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
            _logger.LogError(ex, "Error occurred while handling GetFilesQuery");
            return Response.Fail("An error occurred while processing the request.", FileQueryHandlerErrorCodes.InternalError);
        }
    }
}
