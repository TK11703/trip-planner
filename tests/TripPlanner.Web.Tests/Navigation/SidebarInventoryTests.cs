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
        Assert.Equal(0, notifications.RequestCount);
    }

    [Fact]
    public void SignedInNavigationExposesTripGroupsThemeAndCappedUnreadBadge()
    {
        var notifications = new RecordingNotifications(125);
        ConfigureSignedInNavigation(notifications);
        Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>().NavigateTo("/shared?page=2");

        var cut = Render<CascadingAuthenticationState>(parameters => parameters.AddChildContent<NavMenu>());

        cut.WaitForAssertion(() => Assert.Contains("99+", cut.Markup));
        Assert.Contains("New Trip", cut.Markup);
        Assert.Contains("/trips/new?returnUrl=%2Ftrips", cut.Markup);
        Assert.Contains("href=\"/trips\"", cut.Markup);
        Assert.Contains("href=\"/shared\"", cut.Markup);
        Assert.Contains("href=\"/favorites\"", cut.Markup);
        Assert.Contains("href=\"/profile\"", cut.Markup);
        Assert.Contains("href=\"/inbox/drafts\"", cut.Markup);
        Assert.Contains("href=\"/notifications\"", cut.Markup);
        Assert.Contains("href=\"MicrosoftIdentity/Account/SignOut\"", cut.Markup);
        Assert.Contains("aria-label=\"Theme preference\"", cut.Markup);
        Assert.Single(cut.FindAll("[aria-label='Theme preference']"));
        Assert.Equal("page", cut.Find("a[href='/shared']").GetAttribute("aria-current"));
        Assert.Null(cut.Find("a[href='/trips']").GetAttribute("aria-current"));
        Assert.False(string.IsNullOrWhiteSpace(cut.Find(".account-name").TextContent));
        Assert.DoesNotContain("dropdown", cut.Markup, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(1, notifications.RequestCount);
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
            ("/shared?page=2", "/shared"),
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
            ("/shared", "/shared")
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
        Assert.Single(cut.FindAll(".sidebar-identity"));
        Assert.Equal(1, notifications.RequestCount);
    }

    [Fact]
    public void NotificationNetworkFailureDoesNotBreakNavigationOrLeaveAStaleBadge()
    {
        var notifications = new RecordingNotifications(37, new HttpRequestException("offline"));
        ConfigureSignedInNavigation(notifications);

        var cut = Render<CascadingAuthenticationState>(parameters => parameters.AddChildContent<NavMenu>());

        cut.WaitForAssertion(() => Assert.Contains("href=\"/shared\"", cut.Markup));
        Assert.DoesNotContain("notification-badge", cut.Markup);
    }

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
        JSInterop.Setup<string>("tripPlannerTheme.getAppliedMode").SetResult("light");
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
        public Task<int> GetUnreadCountAsync(CancellationToken ct = default)
        {
            RequestCount++;
            return failure is null ? Task.FromResult(unreadCount) : Task.FromException<int>(failure);
        }

        public Task<IReadOnlyList<NotificationResponse>> GetListAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<bool> MarkReadAsync(Guid notificationId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<int> MarkAllReadAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<CompleteNotificationResponse?> CompleteAsync(Guid notificationId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<bool> DeleteAsync(Guid notificationId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<NotificationPreferencesResponse?> GetPreferencesAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<NotificationPreferenceResponse?> UpdatePreferenceAsync(string category, UpdateNotificationPreferenceRequest request, CancellationToken ct = default) => throw new NotSupportedException();
    }

}
