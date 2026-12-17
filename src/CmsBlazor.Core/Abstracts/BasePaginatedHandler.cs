using CmsBlazor.Core.Commons;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.Core.Abstracts;
public abstract class BasePaginatedHandler<TSealedItemResult, TSealedPaginatedResponse>
where TSealedPaginatedResponse : BasePaginatedResponse<TSealedItemResult, TSealedPaginatedResponse>, new()
where TSealedItemResult : BaseItemResult<TSealedItemResult>, new()
{
    protected TSealedPaginatedResponse Response { get; } = new TSealedPaginatedResponse();
    protected readonly IServiceProvider _serviceProvider;

    public BasePaginatedHandler(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    protected virtual async Task<TSealedPaginatedResponse> ToResponseAsync(IList<TSealedItemResult> items, int totalCount = 0, int totalFilteredCount = 0)
    {
        var itemResult = new PaginatedResult<TSealedItemResult>
        {
            Items = items,
            TotalCount = totalCount,
            TotalFilteredCount = totalFilteredCount
        };
        Response.Data = itemResult;
        return Response.Ok("Operation successful.");
    }

    protected virtual async Task<TSealedPaginatedResponse> ToResponseAsync(IQueryable<TSealedItemResult> queryable, int totalCount = 0, int totalFilteredCount = 0)
    {
        var items = await queryable.ToListAsync();
        return await ToResponseAsync(items, totalCount, totalFilteredCount);
    }
}