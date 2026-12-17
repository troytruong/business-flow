using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.Core.Abstracts;
public abstract class BaseHandler<TSealedItemResult, TSealedResponse>
where TSealedItemResult : BaseItemResult<TSealedItemResult>, new()
where TSealedResponse : BaseResponse<TSealedItemResult, TSealedResponse>, new()
{
    protected TSealedResponse Response { get; } = new TSealedResponse();
    protected readonly IServiceProvider _serviceProvider;

    public BaseHandler(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    protected virtual async Task<TSealedResponse> ToResponseAsync(IQueryable<TSealedItemResult> queryable, CancellationToken cancellationToken = default)
    {
        var itemResult = await queryable.FirstOrDefaultAsync(cancellationToken);
        return await ToResponseAsync(itemResult);
    }

    protected virtual async Task<TSealedResponse> ToResponseAsync(TSealedItemResult itemResult)
    {
        Response.Data = itemResult;
        return Response.Ok("Operation successful.");
    }
}