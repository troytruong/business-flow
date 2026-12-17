using CmsBlazor.BusinessCommands.BackOffice.Users.QueryExtensions;
using CmsBlazor.BusinessCommands.BackOffice.Users.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Users.QueryHandlers;

public class GetUsersQueryHandler :
    BasePaginatedHandler<UserItemResult, UserPaginatedResponse>,
    IRequestHandler<GetUsersQuery, UserPaginatedResponse>
{
    private readonly IBackOfficeUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<GetUsersQueryHandler> _logger;

    public GetUsersQueryHandler(
        IServiceProvider serviceProvider,
        IBackOfficeUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<GetUsersQueryHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<UserPaginatedResponse> Handle(GetUsersQuery query, CancellationToken cancellationToken)
    {
        var queryable = _unitOfWork.BackOfficeUserRepository
            .Query
            .AsNoTracking()
            .Where(u => !u.IsDeleted);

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
            _logger.LogError(ex, "Error occurred while handling GetUsersQuery");
            return Response.Fail("An error occurred while processing the request.", UserQueryHandlerErrorCodes.InternalError);
        }
    }
}
