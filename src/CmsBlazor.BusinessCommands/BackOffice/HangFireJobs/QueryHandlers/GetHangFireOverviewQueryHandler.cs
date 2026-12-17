using CmsBlazor.BusinessCommands.BackOffice.HangFireJobs.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.HangFireJobs.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.HangFireJobs.Models.Responses;
using CmsBlazor.Integration.HangFireProvider.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.HangFireJobs.QueryHandlers;

public class GetHangFireOverviewQueryHandler : IRequestHandler<GetHangFireOverviewQuery, HangFireOverviewResponse>
{
    private readonly IHangFireService _hangFireProvider;
    private readonly ILogger<GetHangFireOverviewQueryHandler> _logger;

    public GetHangFireOverviewQueryHandler(IHangFireService hangFireProvider, ILogger<GetHangFireOverviewQueryHandler> logger)
    {
        _hangFireProvider = hangFireProvider;
        _logger = logger;
    }

    public Task<HangFireOverviewResponse> Handle(GetHangFireOverviewQuery query, CancellationToken cancellationToken)
    {
        var response = new HangFireOverviewResponse();
        try
        {
            response.Data = _hangFireProvider.GetOverview();
            return Task.FromResult(response.Ok("Operation successful."));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling GetHangFireOverviewQuery");
            return Task.FromResult(response.Fail("An error occurred while processing the request.", HangFireQueryHandlerErrorCodes.InternalError));
        }
    }
}
