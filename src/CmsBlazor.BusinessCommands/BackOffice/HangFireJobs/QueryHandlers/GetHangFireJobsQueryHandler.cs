using CmsBlazor.BusinessCommands.BackOffice.HangFireJobs.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.HangFireJobs.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.HangFireJobs.Models.Responses;
using CmsBlazor.Integration.HangFireProvider.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.HangFireJobs.QueryHandlers;

public class GetHangFireJobsQueryHandler : IRequestHandler<GetHangFireJobsQuery, HangFireJobsResponse>
{
    private readonly IHangFireService _hangFireProvider;
    private readonly ILogger<GetHangFireJobsQueryHandler> _logger;

    public GetHangFireJobsQueryHandler(IHangFireService hangFireProvider, ILogger<GetHangFireJobsQueryHandler> logger)
    {
        _hangFireProvider = hangFireProvider;
        _logger = logger;
    }

    public Task<HangFireJobsResponse> Handle(GetHangFireJobsQuery query, CancellationToken cancellationToken)
    {
        var response = new HangFireJobsResponse();
        // From and Count are in range -- the route's annotations checked.
        try
        {
            response.Data = _hangFireProvider.GetJobs(query.State, query.From, query.Count);
            return Task.FromResult(response.Ok("Operation successful."));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling GetHangFireJobsQuery for state {State}", query.State);
            return Task.FromResult(response.Fail("An error occurred while processing the request.", HangFireQueryHandlerErrorCodes.InternalError));
        }
    }
}
