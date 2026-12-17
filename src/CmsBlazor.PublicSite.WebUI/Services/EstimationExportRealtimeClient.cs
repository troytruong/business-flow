using CmsBlazor.PublicSite.WebUI.Models;
using CmsBlazor.PublicSite.WebUI.Options;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Options;

namespace CmsBlazor.PublicSite.WebUI.Services;

// Wraps a HubConnection to PublicSite.WebApi's EstimationExportHub, so a page learns the instant
// a related Hangfire job finishes, instead of only finding out on the next click/reload. Despite
// the name, this now carries TWO message types on the one connection: MyEstimates.razor listens
// for StatusChanged (EstimationExportProcessor finishing a PDF render) and EstimateDetail.razor
// listens for InviteSent (EstimationSharingInviteProcessor finishing an invite email send) --
// see EstimationSharingInviteNotifier's own comment on the server side for why this reuses one
// Hub/connection instead of standing up a second one.
//
// Registered AddScoped -- one instance per Blazor Server circuit, matching CurrentConsumerAccessor.
// This must NOT be a singleton: SignalR group membership is per-CONNECTION (EstimationExportHub
// joins each connection to a group keyed by ITS OWN consumer), so one shared connection across
// every circuit on this WebUI server would only ever belong to whichever consumer started it last.
//
// This runs entirely server-side -- Blazor Server components execute on the server, so this
// HubConnection is a plain outbound network call from the WebUI's own process to PublicSite.WebApi,
// not a browser WebSocket. That sidesteps the usual "browser can't set custom headers on a
// WebSocket handshake" problem: AccessTokenProvider below is honoured across every transport.
public sealed class EstimationExportRealtimeClient : IAsyncDisposable
{
    // Must match EstimationExportNotifier.MethodName / EstimationSharingInviteNotifier.MethodName
    // on the server -- duplicated here rather than shared because this app has zero project
    // references to backend code (see CLAUDE.md).
    private const string StatusChangedMethodName = "EstimationExportStatusChanged";
    private const string InviteSentMethodName = "EstimationSharingInviteSent";

    private readonly string _hubUrl;
    private HubConnection? _connection;

    public event Func<EstimationExportStatusChangedMessage, Task>? StatusChanged;
    public event Func<EstimationSharingInviteSentMessage, Task>? InviteSent;

    public EstimationExportRealtimeClient(IOptions<CmsApiOptions> cmsApiOptions)
    {
        _hubUrl = $"{cmsApiOptions.Value.PublicSiteBaseUrl.TrimEnd('/')}/hubs/estimation-export";
    }

    // Safe to call every time a page that wants updates initializes (e.g. re-navigating to
    // /estimates within the same circuit) -- a connection already in place is reused as-is.
    public async Task StartAsync(string consumerAccessToken, CancellationToken cancellationToken = default)
    {
        if (_connection is not null)
        {
            return;
        }

        var connection = new HubConnectionBuilder()
            .WithUrl(_hubUrl, options =>
            {
                // The .NET SignalR client sends this as a real Authorization header for the
                // negotiate/HTTP calls and via query string for the WebSocket upgrade -- server
                // side, PublicSite.WebApi's Program.cs accepts the query-string form only for this
                // hub's own path (see the JwtBearerOptions.OnMessageReceived override there).
                options.AccessTokenProvider = () => Task.FromResult<string?>(consumerAccessToken);
            })
            .WithAutomaticReconnect()
            .Build();

        connection.On<EstimationExportStatusChangedMessage>(StatusChangedMethodName, async message =>
        {
            if (StatusChanged is { } handler)
            {
                await handler(message);
            }
        });

        connection.On<EstimationSharingInviteSentMessage>(InviteSentMethodName, async message =>
        {
            if (InviteSent is { } handler)
            {
                await handler(message);
            }
        });

        await connection.StartAsync(cancellationToken);
        _connection = connection;
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
        {
            await _connection.DisposeAsync();
        }
    }
}
