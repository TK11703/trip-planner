using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using TripPlanner.Contracts.Notifications;
using TripPlanner.Contracts.Theme;
using TripPlanner.Web.Components.Layout;
using TripPlanner.Web.Features.Notifications;
using TripPlanner.Web.Features.Theme;

namespace TripPlanner.Web.Tests.Navigation;

public sealed class SidebarInventoryTests : BunitContext
{
    [Fact]
    public void VisitorSeesOnlyPublicDestinationsAndSignInWithoutNotificationRequest()
    {
        var notifications = new RecordingNotifications(42);
        Services.AddSingleton<INotificationApiClient>(notifications);
        this.AddAuthorization().SetNotAuthorized();
        this.AddThemeServices();
        SetupSidebarModule();

        var cut = Render<CascadingAuthenticationState>(parameters => parameters.AddChildContent<NavMenu>());

        Assert.Contains("aria-label=\"Trip Planner home\"", cut.Markup);
        Assert.Contains("href=\"MicrosoftIdentity/Account/SignIn\"", cut.Markup);
        Assert.Contains("href=\"/faq\"", cut.Markup);
        Assert.Contains("href=\"/about\"", cut.Markup);
        Assert.DoesNotContain("href=\"/trips\"", cut.Markup);
        Assert.DoesNotContain("href=\"/shared\"", cut.Markup);
        Assert.DoesNotContain("href=\"/favorites\"", cut.Markup);
        Assert.DoesNotContain("dropdown", cut.Markup, StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(cut.Find(".sidebar-shell .sidebar-toggle"));
        var signIn = cut.Find(".sidebar-nav a[href='MicrosoftIdentity/Account/SignIn']");
        Assert.Equal("Sign in", signIn.TextContent);
        Assert.NotNull(signIn.QuerySelector("svg[aria-hidden='true']"));
        Assert.Empty(cut.FindAll("a[href='/notifications']"));
        Assert.Empty(cut.FindAll(".sidebar-profile"));
        Assert.Empty(cut.FindAll(".theme-selector"));
        Assert.Empty(cut.FindAll("input[type='search']"));
        Assert.Empty(cut.FindAll(".topbar-search"));

        Assert.Equal(["Explore", "Help", "Account"],
            cut.FindAll(".sidebar-group-title").Select(heading => heading.TextContent));
        Assert.Empty(cut.FindAll("a[href='/inbox/drafts'], a[href='/profile']"));
        Assert.Equal(0, notifications.RequestCount);
    }

    [Fact]
    public void SignedInNavigationExposesTripGroupsThemeAndCappedUnreadBadge()
    {
        var notifications = new RecordingNotifications(125);
        ConfigureSignedInNavigation(notifications);
        Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>().NavigateTo("/trips?scope=shared&page=2");

        var cut = Render<CascadingAuthenticationState>(parameters => parameters.AddChildContent<NavMenu>());

        cut.WaitForAssertion(() => Assert.Contains("99+", cut.Markup));
        Assert.Contains("New Trip", cut.Markup);
        Assert.Contains("/trips/new?returnUrl=%2Ftrips", cut.Markup);
        Assert.Contains("href=\"/trips\"", cut.Markup);
        Assert.DoesNotContain("href=\"/shared\"", cut.Markup);
        Assert.Contains("href=\"/favorites\"", cut.Markup);
        Assert.Contains("href=\"/profile\"", cut.Markup);
        Assert.Contains("href=\"/inbox/drafts\"", cut.Markup);
        Assert.Contains("href=\"/notifications\"", cut.Markup);
        Assert.Contains("href=\"MicrosoftIdentity/Account/SignOut\"", cut.Markup);
        Assert.Empty(cut.FindAll("[aria-label='Theme preference']"));
        Assert.Single(cut.FindAll(".sidebar-nav a[href='/inbox/drafts']"));
        Assert.Equal(["Plan", "Review", "Help", "Account"],
            cut.FindAll(".sidebar-group-title").Select(heading => heading.TextContent));
        Assert.Equal(["New Trip", "Trips", "Favorites", "Currency converter"], GroupLabels(cut, "Plan"));
        Assert.Equal(["Inbox", "Notifications"], GroupLabels(cut, "Review"));
        Assert.Equal(["FAQ", "About"], GroupLabels(cut, "Help"));
        Assert.Equal(["Profile Settings", "Sign out"], GroupLabels(cut, "Account"));
        Assert.NotNull(cut.Find(".sidebar-brand + .sidebar-profile .account-avatar svg"));
        Assert.Equal("traveler@example.test", cut.Find(".sidebar-profile .account-name").TextContent);
        Assert.NotNull(cut.Find(".sidebar-profile a[href='/profile'][aria-label='Profile settings'] svg"));
        Assert.Equal(2, cut.FindAll("a[href='/profile']").Count);
        Assert.Single(cut.FindAll(".sidebar-nav a[href='/profile']"));
        Assert.Equal("page", cut.Find(".sidebar-nav a[href='/trips']").GetAttribute("aria-current"));
        Assert.Empty(cut.FindAll("a[href='/shared']"));
        Assert.False(string.IsNullOrWhiteSpace(cut.Find(".account-name").TextContent));
        Assert.DoesNotContain("dropdown", cut.Markup, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(cut.FindAll("header"));
        Assert.Empty(cut.FindAll(".topbar-new-trip, .topbar-icon-button, .topbar-sign-in"));
        var notificationsLink = cut.Find(".sidebar-nav a[href='/notifications']");
        Assert.Null(notificationsLink.GetAttribute("aria-label"));
        Assert.Contains("99+ total", notificationsLink.TextContent);
        Assert.NotNull(cut.Find(".sidebar-nav a[href='MicrosoftIdentity/Account/SignOut']"));
        Assert.Equal(1, notifications.RequestCount);
    }

    [Fact]
    public async Task CompactSidebarKeepsNamedIconLinksAndTheExpandButton()
    {
        ConfigureSignedInNavigation(new RecordingNotifications(0));
        var cut = Render<CascadingAuthenticationState>(parameters => parameters.AddChildContent<NavMenu>());

        await cut.Find(".sidebar-shell .sidebar-toggle").ClickAsync();

        Assert.Contains("sidebar-collapsed", cut.Find(".sidebar-shell").ClassList);
        Assert.All(cut.FindAll(".sidebar-nav a"), link =>
        {
            Assert.False(string.IsNullOrWhiteSpace(link.GetAttribute("aria-label")));
            Assert.False(string.IsNullOrWhiteSpace(link.GetAttribute("title")));
            Assert.NotNull(link.QuerySelector("svg[aria-hidden='true']"));
        });
        Assert.Equal("Expand navigation", cut.Find(".sidebar-toggle").GetAttribute("aria-label"));
        Assert.NotNull(cut.Find(".sidebar-profile-settings[aria-label='Profile settings'] svg"));
        Assert.Null(cut.Find(".sidebar-brand .brand-mark").QuerySelector(".brand-mark-icon + span"));
    }

    [Fact]
    public async Task MovedDestinationsTrackTheCurrentPageWithoutReloading()
    {
        ConfigureSignedInNavigation(new RecordingNotifications(0));
        var cut = Render<CascadingAuthenticationState>(parameters => parameters.AddChildContent<NavMenu>());
        var menu = cut.FindComponent<NavMenu>().Instance;

        foreach (var destination in new[] { "/inbox/drafts", "/inbox/drafts/new", "/inbox/history", "/profile" })
        {
            await cut.InvokeAsync(() => menu.OnBrowserLocationChanged(destination));
            var current = Assert.Single(cut.FindAll("a[aria-current='page']"));
            Assert.Equal(destination == "/profile" ? "/profile" : "/inbox/drafts", current.GetAttribute("href"));
            Assert.Contains("active", current.ClassList);
            Assert.NotNull(current.Closest(".sidebar-nav"));
            var settingsCog = cut.Find(".sidebar-profile-settings");
            Assert.DoesNotContain("active", settingsCog.ClassList);
            Assert.Null(settingsCog.GetAttribute("aria-current"));
        }
    }

    [Fact]
    public void SignedInNavigationUpdatesActiveDestinationWithoutRecreatingTheMenu()
    {
        var notifications = new RecordingNotifications(0);
        ConfigureSignedInNavigation(notifications);
        var navigation = Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>();
        navigation.NavigateTo("/trips");
        var cut = Render<CascadingAuthenticationState>(parameters => parameters.AddChildContent<NavMenu>());

        foreach (var (destination, expectedHref) in new[]
        {
            ("/favorites", "/favorites"),
            ("/about", "/about"),
            ("/favorites/new?returnUrl=%2Ffavorites", "/favorites"),
            ("/trips?scope=shared&page=2", "/trips"),
            ("/inbox/drafts", "/inbox/drafts"),
            ("/profile", "/profile"),
            ("/trips/new?returnUrl=%2Ftrips", "/trips")
        })
        {
            navigation.NavigateTo(destination);

            cut.WaitForAssertion(() =>
            {
                var active = Assert.Single(cut.FindAll("a.sidebar-link.active"));
                Assert.Equal(expectedHref, active.GetAttribute("href"));
                Assert.Equal("page", active.GetAttribute("aria-current"));
                Assert.Single(cut.FindAll("a[aria-current='page']"));
            });
        }

        Assert.Equal(1, notifications.RequestCount);
    }

    [Fact]
    public async Task BrowserLocationUpdatesActiveDestinationWhenNavigationManagerStillHasPreviousUrl()
    {
        ConfigureSignedInNavigation(new RecordingNotifications(0));
        var navigation = Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>();
        navigation.NavigateTo("/trips");
        var cut = Render<CascadingAuthenticationState>(parameters => parameters.AddChildContent<NavMenu>());
        var menu = cut.FindComponent<NavMenu>().Instance;

        foreach (var (destination, expectedHref) in new[]
        {
            ("/favorites", "/favorites"),
            ("/about", "/about"),
            ("/favorites/new", "/favorites"),
            ("/trips", "/trips")
        })
        {
            await cut.InvokeAsync(() => menu.OnBrowserLocationChanged(destination));

            cut.WaitForAssertion(() =>
            {
                var active = Assert.Single(cut.FindAll("a.sidebar-link.active"));
                Assert.Equal(expectedHref, active.GetAttribute("href"));
                Assert.Equal("page", active.GetAttribute("aria-current"));
                Assert.Single(cut.FindAll("a[aria-current='page']"));
            });
        }

        Assert.EndsWith("/trips", navigation.Uri, StringComparison.Ordinal);
    }

    [Fact]
    public void VisitorNavigationUpdatesActiveDestinationWithoutRecreatingTheMenu()
    {
        Services.AddSingleton<INotificationApiClient>(new RecordingNotifications(0));
        this.AddAuthorization().SetNotAuthorized();
        this.AddThemeServices();
        SetupSidebarModule();
        var navigation = Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>();
        navigation.NavigateTo("/");
        var cut = Render<CascadingAuthenticationState>(parameters => parameters.AddChildContent<NavMenu>());

        foreach (var destination in new[] { "/faq", "/about", "/" })
        {
            navigation.NavigateTo(destination);

            cut.WaitForAssertion(() =>
            {
                var active = Assert.Single(cut.FindAll("a.sidebar-link.active"));
                Assert.Equal(destination, active.GetAttribute("href"));
                Assert.Equal("page", active.GetAttribute("aria-current"));
                Assert.Single(cut.FindAll("a[aria-current='page']"));
            });
        }
    }

    [Fact]
    public void UnreadBadgeIsAbsentForZeroCount()
    {
        var notifications = new RecordingNotifications(0);
        ConfigureSignedInNavigation(notifications);
        var cut = Render<CascadingAuthenticationState>(parameters => parameters.AddChildContent<NavMenu>());

        cut.WaitForAssertion(() => Assert.DoesNotContain("notification-badge", cut.Markup));
        Assert.Single(cut.FindAll(".sidebar-profile"));
        Assert.Equal(1, notifications.RequestCount);
    }

    [Fact]
    public void NotificationNetworkFailureDoesNotBreakNavigationOrLeaveAStaleBadge()
    {
        var notifications = new RecordingNotifications(37, new HttpRequestException("offline"));
        ConfigureSignedInNavigation(notifications);

        var cut = Render<CascadingAuthenticationState>(parameters => parameters.AddChildContent<NavMenu>());

        cut.WaitForAssertion(() => Assert.Contains("href=\"/favorites\"", cut.Markup));
        Assert.DoesNotContain("notification-badge", cut.Markup);
    }

    private static string[] GroupLabels(IRenderedComponent<CascadingAuthenticationState> cut, string group)
        => cut.FindAll(".sidebar-group")
            .Single(candidate => candidate.QuerySelector(".sidebar-group-title")?.TextContent == group)
            .QuerySelectorAll(".sidebar-link-label")
            .Select(label => label.TextContent)
            .ToArray();

    private void ConfigureSignedInNavigation(RecordingNotifications notifications)
    {
        Services.AddSingleton<INotificationApiClient>(notifications);
        this.AddAuthorization().SetAuthorized("traveler@example.test");
        ConfigureTheme();
        SetupSidebarModule();
    }

    private void ConfigureTheme()
    {
        Services.AddScoped<ThemeStateService>();
        Services.AddSingleton<IThemePreferenceApiClient>(new ThemePreferenceClient());
        Services.AddScoped<AccountThemeInitializer>();
        JSInterop.SetupVoid("tripPlannerTheme.applyTheme", _ => true);
        JSInterop.Setup<string>("tripPlannerTheme.getChosenMode").SetResult("light");
    }

    private void SetupSidebarModule()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        JSInterop.SetupModule("./js/sidebarNavigation.js").Mode = JSRuntimeMode.Loose;
    }

    private sealed class ThemePreferenceClient : IThemePreferenceApiClient
    {
        public Task<ThemePreferenceResponse?> GetAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<ThemePreferenceResponse?>(null);

        public Task<ThemePreferenceResponse> SaveAsync(TripPlanner.Contracts.Theme.ThemeMode mode, CancellationToken cancellationToken = default)
            => Task.FromResult(new ThemePreferenceResponse(mode, ThemePreferenceSource.AccountPreference, DateTimeOffset.UtcNow));
    }

    private sealed class RecordingNotifications(int unreadCount, Exception? failure = null) : INotificationApiClient
    {
        public int RequestCount { get; private set; }
        public Task<int> GetTotalCountAsync(CancellationToken ct = default)
        {
            RequestCount++;
            return failure is null ? Task.FromResult(unreadCount) : Task.FromException<int>(failure);
        }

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
