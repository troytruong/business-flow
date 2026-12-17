using CmsBlazor.BusinessCommands.BackOffice.Consumers.QueryExtensions;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Consumers.QueryHandlers;

public class GetConsumersQueryHandler :
    BasePaginatedHandler<ConsumerItemResult, ConsumerPaginatedResponse>,
    IRequestHandler<GetConsumersQuery, ConsumerPaginatedResponse>
{
    private readonly IConsumerUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<GetConsumersQueryHandler> _logger;

    public GetConsumersQueryHandler(
        IServiceProvider serviceProvider,
        IConsumerUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<GetConsumersQueryHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<ConsumerPaginatedResponse> Handle(GetConsumersQuery query, CancellationToken cancellationToken)
    {
        var queryable = _unitOfWork.ConsumerRepository.Query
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

            var consumers = await queryable.Select(u => new ConsumerItemResult
            {
                Id = u.Id,
                ClientId = u.ClientId,
                FullName = u.FullName,
                Email = u.Email ?? string.Empty,
                UserName = u.UserName ?? string.Empty,
                IsDeleted = u.IsDeleted,
                MustChangePassword = u.MustChangePassword,
                Role = u.Roles.Select(r => r.Name).FirstOrDefault() ?? string.Empty,
                CreatedDate = u.CreatedDate,
                ModifiedDate = u.ModifiedDate
            }).ToListAsync(cancellationToken);

            return await ToResponseAsync(consumers, totalCount, totalFilteredCount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling GetConsumersQuery");
            return Response.Fail("An error occurred while processing the request.", ConsumerQueryHandlerErrorCodes.InternalError);
        }
    }
}
