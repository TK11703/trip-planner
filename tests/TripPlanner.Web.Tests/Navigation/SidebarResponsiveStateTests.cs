using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using TripPlanner.Contracts.Notifications;
using TripPlanner.Web.Components.Layout;
using TripPlanner.Web.Features.Notifications;

namespace TripPlanner.Web.Tests.Navigation;

public sealed class SidebarResponsiveStateTests : BunitContext
{
    [Fact]
    public async Task WideNavigationControlHasAccessibleStateAndCanCollapseAndRestoreTheMenu()
    {
        Services.AddSingleton<INotificationApiClient>(new NoopNotifications());
        this.AddAuthorization().SetNotAuthorized();
        this.AddThemeServices();
        JSInterop.Mode = JSRuntimeMode.Loose;
        JSInterop.SetupModule("./js/sidebarNavigation.js").Mode = JSRuntimeMode.Loose;

        var cut = Render<CascadingAuthenticationState>(parameters => parameters.AddChildContent<NavMenu>());
        var toggle = cut.Find(".sidebar-shell .sidebar-toggle");

        Assert.Equal("Collapse navigation", toggle.GetAttribute("aria-label"));
        Assert.Equal("sidebar-content", toggle.GetAttribute("aria-controls"));
        Assert.Equal("true", toggle.GetAttribute("aria-expanded"));

        await toggle.ClickAsync();

        Assert.Contains("sidebar-collapsed", cut.Find(".sidebar-shell").ClassName);
        Assert.Equal("false", cut.Find(".sidebar-toggle").GetAttribute("aria-expanded"));

        await cut.Find(".sidebar-toggle").ClickAsync();

        Assert.Contains("sidebar-expanded", cut.Find(".sidebar-shell").ClassName);
        Assert.Equal("true", cut.Find(".sidebar-toggle").GetAttribute("aria-expanded"));
    }

    [Fact]
    public async Task MobileDrawerMakesTheNavigationButtonInertAndRestoresItWhenClosed()
    {
        Services.AddSingleton<INotificationApiClient>(new NoopNotifications());
        this.AddAuthorization().SetNotAuthorized();
        this.AddThemeServices();
        JSInterop.Mode = JSRuntimeMode.Loose;
        JSInterop.SetupModule("./js/sidebarNavigation.js").Mode = JSRuntimeMode.Loose;
        var cut = Render<CascadingAuthenticationState>(parameters => parameters.AddChildContent<NavMenu>());
        var menu = cut.FindComponent<NavMenu>().Instance;

        await cut.InvokeAsync(() => menu.OnViewportChanged(true));
        await cut.Find(".sidebar-toggle").ClickAsync();

        Assert.True(cut.Find(".sidebar-toggle").HasAttribute("inert"));
        Assert.Equal("dialog", cut.Find("#sidebar-content").GetAttribute("role"));
        Assert.Equal("true", cut.Find("#sidebar-content").GetAttribute("aria-modal"));

        await cut.Find(".sidebar-close").ClickAsync();

        Assert.False(cut.Find(".sidebar-toggle").HasAttribute("inert"));
        Assert.Null(cut.Find("#sidebar-content").GetAttribute("role"));
        Assert.Equal("false", cut.Find(".sidebar-toggle").GetAttribute("aria-expanded"));
    }

    private sealed class NoopNotifications : INotificationApiClient
    {
        public Task<int> GetTotalCountAsync(CancellationToken ct = default) => Task.FromResult(0);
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
