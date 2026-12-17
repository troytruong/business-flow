using CmsBlazor.BusinessCommands.BackOffice.HangFireJobs.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.HangFireJobs.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.HangFireJobs.Models.Responses;
using CmsBlazor.Integration.HangFireProvider.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.HangFireJobs.QueryHandlers;

public class GetRecurringJobsQueryHandler : IRequestHandler<GetRecurringJobsQuery, RecurringJobsResponse>
{
    private readonly IHangFireService _hangFireProvider;
    private readonly ILogger<GetRecurringJobsQueryHandler> _logger;

    public GetRecurringJobsQueryHandler(IHangFireService hangFireProvider, ILogger<GetRecurringJobsQueryHandler> logger)
    {
        _hangFireProvider = hangFireProvider;
        _logger = logger;
    }

    public Task<RecurringJobsResponse> Handle(GetRecurringJobsQuery query, CancellationToken cancellationToken)
    {
        var response = new RecurringJobsResponse();
        try
        {
            response.Data = _hangFireProvider.GetRecurringJobs();
            return Task.FromResult(response.Ok("Operation successful."));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling GetRecurringJobsQuery");
            return Task.FromResult(response.Fail("An error occurred while processing the request.", HangFireQueryHandlerErrorCodes.InternalError));
        }
    }
}
