using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.QueryExtensions;
using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.QueryHandlers;

public class GetNDISRegistrationGroupsQueryHandler :
    BasePaginatedHandler<NDISRegistrationGroupItemResult, NDISRegistrationGroupPaginatedResponse>,
    IRequestHandler<GetNDISRegistrationGroupsQuery, NDISRegistrationGroupPaginatedResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<GetNDISRegistrationGroupsQueryHandler> _logger;

    public GetNDISRegistrationGroupsQueryHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<GetNDISRegistrationGroupsQueryHandler> logger) : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<NDISRegistrationGroupPaginatedResponse> Handle(GetNDISRegistrationGroupsQuery query, CancellationToken cancellationToken)
    {
        var queryable = _unitOfWork.NDISRegistrationGroupRepository.Query.AsNoTracking();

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
            _logger.LogError(ex, "Error occurred while handling GetNDISRegistrationGroupsQuery");
            return Response.Fail("An error occurred while processing the request.", NDISRegistrationGroupQueryHandlerErrorCodes.InternalError);
        }
    }
}
