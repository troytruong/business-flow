using CmsBlazor.BusinessCommands.BackOffice.HangFireJobs.Models.Responses;
using CmsBlazor.Integration.HangFireProvider.Models;
using MediatR;

namespace CmsBlazor.BusinessCommands.BackOffice.HangFireJobs.Interfaces.Queries;

public record GetHangFireOverviewQuery : IRequest<HangFireOverviewResponse>;

public record GetRecurringJobsQuery : IRequest<RecurringJobsResponse>;

public record GetHangFireJobsQuery(HangFireJobState State, int From, int Count) : IRequest<HangFireJobsResponse>
{
    // A page is at most this many jobs -- the route's annotations hold From and Count to it.
    public const int MaxCount = 200;
    public const string PagingMessage = "From must be >= 0 and Count must be between 1 and 200.";
}
