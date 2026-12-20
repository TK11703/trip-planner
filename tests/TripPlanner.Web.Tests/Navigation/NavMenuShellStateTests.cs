using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using TripPlanner.Contracts.Notifications;
using TripPlanner.Web.Components.Layout;
using TripPlanner.Web.Features.Navigation;
using TripPlanner.Web.Features.Notifications;

namespace TripPlanner.Web.Tests.Navigation;

/// <summary><c>NavMenu</c> is the only writer of the shared shell state; the bottom bar only reads it.</summary>
public sealed class NavMenuShellStateTests : BunitContext
{
    private ControllableAuthenticationStateProvider? _auth;

    private ShellNavigationState Configure(bool signedIn = true, int unread = 0, bool register = true)
    {
        Services.AddSingleton<INotificationApiClient>(new FixedNotifications(unread));
        var auth = this.AddAuthorization();
        if (signedIn) auth.SetAuthorized("traveler@example.test");
        else auth.SetNotAuthorized();
        Services.AddSingleton<AuthenticationStateProvider>(_auth = new ControllableAuthenticationStateProvider(signedIn));
        this.AddThemeServices();
        JSInterop.Mode = JSRuntimeMode.Loose;
        JSInterop.SetupModule("./js/sidebarNavigation.js").Mode = JSRuntimeMode.Loose;
        if (register) Services.AddSingleton<ShellNavigationState>();
        return register ? Services.GetRequiredService<ShellNavigationState>() : new ShellNavigationState();
    }

    private IRenderedComponent<CascadingAuthenticationState> RenderMenu()
        => Render<CascadingAuthenticationState>(parameters => parameters.AddChildContent<NavMenu>());

    [Fact]
    public async Task PublishesTheInitialAndEveryLaterPath()
    {
        var state = Configure();
        Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>().NavigateTo("/inbox/drafts?x=1");

        var cut = RenderMenu();
        var menu = cut.FindComponent<NavMenu>().Instance;
        Assert.Equal("/inbox/drafts", state.CurrentPath);

        Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>().NavigateTo("/favorites/new?returnUrl=%2Ffavorites");
        cut.WaitForAssertion(() => Assert.Equal("/favorites/new", state.CurrentPath));

        await cut.InvokeAsync(() => menu.OnBrowserLocationChanged("/profile"));
        Assert.Equal("/profile", state.CurrentPath);
    }

    [Fact]
    public void PublishesTheUnreadCountAfterTheRefresh()
    {
        var state = Configure(unread: 7);

        RenderMenu();

        Assert.Equal(7, state.UnreadCount);
    }

    [Fact]
    public async Task DrawerIsReadyOnlyAfterTheViewportCallbackAndOpenOnlyWhenNarrowAndOpen()
    {
        var state = Configure();
        var cut = RenderMenu();
        var menu = cut.FindComponent<NavMenu>().Instance;
        Assert.False(state.DrawerReady);
        Assert.False(state.DrawerOpen);

        await cut.InvokeAsync(() => menu.OnViewportChanged(true));
        Assert.True(state.DrawerReady);
        Assert.False(state.DrawerOpen);

        await cut.Find(".sidebar-toggle").ClickAsync();
        Assert.True(state.DrawerOpen);

        await cut.Find(".sidebar-close").ClickAsync();
        Assert.False(state.DrawerOpen);

        await cut.Find(".sidebar-toggle").ClickAsync();
        await cut.InvokeAsync(() => menu.OnViewportChanged(false));
        Assert.False(state.DrawerOpen);

        await cut.Find(".sidebar-toggle").ClickAsync();
        Assert.False(state.DrawerOpen);
        Assert.Contains("sidebar-collapsed", cut.Find(".sidebar-shell").ClassList);
    }

    [Fact]
    public async Task EscapeAndDestinationSelectionCloseTheDrawerInTheSharedState()
    {
        var state = Configure();
        var cut = RenderMenu();
        var menu = cut.FindComponent<NavMenu>().Instance;
        await cut.InvokeAsync(() => menu.OnViewportChanged(true));

        await cut.Find(".sidebar-toggle").ClickAsync();
        Assert.True(state.DrawerOpen);
        await cut.InvokeAsync(() => menu.OnEscape());
        Assert.False(state.DrawerOpen);

        await cut.Find(".sidebar-toggle").ClickAsync();
        Assert.True(state.DrawerOpen);
        await cut.InvokeAsync(() => menu.OnDestinationSelected());
        Assert.False(state.DrawerOpen);
    }

    [Fact]
    public async Task ToggleRequestOpensTheDrawerWhenNarrowAndIsIgnoredOtherwise()
    {
        var state = Configure();
        var cut = RenderMenu();
        var menu = cut.FindComponent<NavMenu>().Instance;

        state.RequestDrawerToggle();
        Assert.False(state.DrawerOpen);

        await cut.InvokeAsync(() => menu.OnViewportChanged(true));
        state.RequestDrawerToggle();
        cut.WaitForAssertion(() => Assert.True(state.DrawerOpen));
        Assert.Contains("sidebar-drawer-open", cut.Find(".sidebar-shell").ClassList);
        Assert.Equal("dialog", cut.Find("#sidebar-content").GetAttribute("role"));

        state.RequestDrawerToggle();
        cut.WaitForAssertion(() => Assert.False(state.DrawerOpen));
    }

    [Fact]
    public void RootGetsTheQuickNavClassWhenSignedInAndNotForVisitors()
    {
        Configure(signedIn: true);
        var signedIn = RenderMenu();
        Assert.Contains("sidebar-has-quick-nav", signedIn.Find(".sidebar-shell").ClassList);
    }

    [Fact]
    public void VisitorRootHasNoQuickNavClassAndListsOnlyPublicDestinations()
    {
        Configure(signedIn: false);

        var cut = RenderMenu();

        Assert.DoesNotContain("sidebar-has-quick-nav", cut.Find(".sidebar-shell").ClassList);
        Assert.Equal(["Home", "FAQ", "About", "Sign in"], cut.FindAll(".sidebar-nav .sidebar-link-label").Select(label => label.TextContent));
    }

    [Fact]
    public async Task UnsubscribesAndResetsTheSharedStateOnDispose()
    {
        var state = Configure();
        var cut = RenderMenu();
        var menu = cut.FindComponent<NavMenu>().Instance;
        await cut.InvokeAsync(() => menu.OnViewportChanged(true));
        await cut.Find(".sidebar-toggle").ClickAsync();
        Assert.True(state.DrawerOpen);

        await DisposeComponentsAsync();

        Assert.False(state.DrawerOpen);
        Assert.False(state.DrawerReady);
        state.RequestDrawerToggle();
        Assert.False(state.DrawerOpen);
    }

    [Fact]
    public void StillRendersWhenTheStateIsNotRegistered()
    {
        Configure(register: false);

        var cut = RenderMenu();

        Assert.NotNull(cut.Find(".sidebar-nav a[href='/trips']"));
    }

    [Fact]
    public void QuickNavClassFollowsSignInAndSignOut()
    {
        Configure(signedIn: false);
        var cut = RenderMenu();
        Assert.DoesNotContain("sidebar-has-quick-nav", cut.Find(".sidebar-shell").ClassList);
        _auth!.Set(signedIn: true);
        cut.WaitForAssertion(() => Assert.Contains("sidebar-has-quick-nav", cut.Find(".sidebar-shell").ClassList));

        _auth.Set(signedIn: false);
        cut.WaitForAssertion(() => Assert.DoesNotContain("sidebar-has-quick-nav", cut.Find(".sidebar-shell").ClassList));
    }
    private sealed class FixedNotifications(int unread) : INotificationApiClient
    {
        public Task<int> GetTotalCountAsync(CancellationToken ct = default) => Task.FromResult(unread);
        public Task<IReadOnlyList<NotificationResponse>> GetListAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<bool> MarkReadAsync(Guid notificationId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<int> MarkAllReadAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<CompleteNotificationResponse?> CompleteAsync(Guid notificationId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<bool> DeleteAsync(Guid notificationId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<int> DeleteAllAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<NotificationPreferencesResponse?> GetPreferencesAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<NotificationPreferenceResponse?> UpdatePreferenceAsync(string category, UpdateNotificationPreferenceRequest request, CancellationToken ct = default) => throw new NotSupportedException();
    }
}
