using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace CmsBlazor.Integration.SignalR.Hubs;

// Pure notification channel -- the client never calls a hub method, it only listens for
// "EstimationExportStatusChanged" (sent by EstimationExportNotifier from
// EstimationExportProcessor, a Hangfire job, once it finishes). [Authorize] relies on the JWT
// bearer scheme PublicSite.WebApi's Program.cs already registers via AddJwtAuthentication(publicSiteJwt)
// -- that host only ever accepts PublicSite consumer tokens, so there's no separate issuer/audience
// check to duplicate here the way CmsPublicSiteAuthorizeAttribute does for MVC controllers.
[Authorize]
public sealed class EstimationExportHub : Hub
{
    // Every connection is added to a group keyed by its OWN authenticated consumer id -- never
    // client-supplied -- so a notification can be targeted at exactly one consumer
    // (EstimationExportNotifier sends to Clients.Group(GroupNameFor(consumerId))) without a
    // connection ever being able to join another consumer's group.
    public override async Task OnConnectedAsync()
    {
        var consumerId = Context.User?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
                       ?? Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (!string.IsNullOrEmpty(consumerId))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, GroupNameFor(consumerId));
        }

        await base.OnConnectedAsync();
    }

    public static string GroupNameFor(string consumerId) => $"consumer:{consumerId}";

    public static string GroupNameFor(Guid consumerId) => GroupNameFor(consumerId.ToString());
}
