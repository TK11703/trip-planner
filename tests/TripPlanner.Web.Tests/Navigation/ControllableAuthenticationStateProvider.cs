using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace TripPlanner.Web.Tests.Navigation;

/// <summary>An authentication state provider whose state tests can change after the components have rendered.</summary>
internal sealed class ControllableAuthenticationStateProvider(bool signedIn) : AuthenticationStateProvider
{
    private Task<AuthenticationState> _state = Task.FromResult(Create(signedIn));

    public override Task<AuthenticationState> GetAuthenticationStateAsync() => _state;

    public void Set(bool signedIn)
    {
        _state = Task.FromResult(Create(signedIn));
        NotifyAuthenticationStateChanged(_state);
    }

    private static AuthenticationState Create(bool signedIn)
        => new(signedIn
            ? new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "traveler@example.test")], "test"))
            : new ClaimsPrincipal(new ClaimsIdentity()));
}
