using Microsoft.AspNetCore.Components.Authorization;

namespace CmsBlazor.PublicSite.WebUI.Services;

// Reads the current consumer's own CmsBlazor JWT (stashed at sign-in, see ConsumerClaimTypes)
// out of the Blazor circuit's authentication state, for components/services to attach as a
// Bearer token on PublicSiteApiClient calls.
public sealed class CurrentConsumerAccessor
{
    private readonly AuthenticationStateProvider _authenticationStateProvider;

    public CurrentConsumerAccessor(AuthenticationStateProvider authenticationStateProvider)
    {
        _authenticationStateProvider = authenticationStateProvider;
    }

    public async Task<string?> GetAccessTokenAsync()
    {
        var state = await _authenticationStateProvider.GetAuthenticationStateAsync();
        return state.User.FindFirst(ConsumerClaimTypes.AccessToken)?.Value;
    }

    public async Task<bool> IsAuthenticatedAsync()
    {
        var state = await _authenticationStateProvider.GetAuthenticationStateAsync();
        return state.User.Identity?.IsAuthenticated ?? false;
    }

    // Despite the name, this is the consumer's unique login identifier (their username, backed by
    // ClaimTypes.Name -- see AccountEndpoints.SignInAsync), not their display name -- kept this way
    // because EstimateTool.razor scopes a shared-kiosk localStorage draft key off it and needs
    // that uniqueness guarantee. For the consumer's actual full name (e.g. to display), use
    // GetDisplayNameAsync instead.
    public async Task<string?> GetFullNameAsync()
    {
        var state = await _authenticationStateProvider.GetAuthenticationStateAsync();
        return state.User.Identity?.Name;
    }

    public async Task<string?> GetDisplayNameAsync()
    {
        var state = await _authenticationStateProvider.GetAuthenticationStateAsync();
        return state.User.FindFirst(ConsumerClaimTypes.DisplayName)?.Value;
    }
}
