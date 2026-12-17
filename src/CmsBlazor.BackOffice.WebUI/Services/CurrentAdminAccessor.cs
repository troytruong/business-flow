using Microsoft.AspNetCore.Components.Authorization;

namespace CmsBlazor.BackOffice.WebUI.Services;

// Reads the current admin's own CmsBlazor JWT (stashed at sign-in, see AdminClaimTypes) out of
// the Blazor circuit's authentication state, for components/services to attach as a Bearer token
// on BackOfficeApiClient calls.
public sealed class CurrentAdminAccessor
{
    private readonly AuthenticationStateProvider _authenticationStateProvider;

    public CurrentAdminAccessor(AuthenticationStateProvider authenticationStateProvider)
    {
        _authenticationStateProvider = authenticationStateProvider;
    }

    public async Task<string?> GetAccessTokenAsync()
    {
        var state = await _authenticationStateProvider.GetAuthenticationStateAsync();
        return state.User.FindFirst(AdminClaimTypes.AccessToken)?.Value;
    }

    public async Task<string?> GetFullNameAsync()
    {
        var state = await _authenticationStateProvider.GetAuthenticationStateAsync();
        return state.User.Identity?.Name;
    }
}
