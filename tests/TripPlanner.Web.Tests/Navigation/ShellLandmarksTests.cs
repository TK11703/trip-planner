using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using TripPlanner.Contracts.Notifications;
using TripPlanner.Web.Components.Layout;
using TripPlanner.Web.Features.Notifications;

namespace TripPlanner.Web.Tests.Navigation;

public sealed class ShellLandmarksTests : BunitContext
{
    private IRenderedComponent<CascadingAuthenticationState> RenderLayout()
    {
        Services.AddSingleton<INotificationApiClient>(new NoopNotifications());
        this.AddAuthorization().SetNotAuthorized();
        this.AddThemeServices();
        JSInterop.Mode = JSRuntimeMode.Loose;
        JSInterop.SetupModule("./js/sidebarNavigation.js").Mode = JSRuntimeMode.Loose;
        return Render<CascadingAuthenticationState>(parameters => parameters.AddChildContent<MainLayout>());
    }

    [Fact]
    public void SkipLinkIsTheFirstFocusableElementAndTargetsTheMainRegion()
    {
        var cut = RenderLayout();

        var first = cut.Find("a, button, input, select, textarea, [tabindex]");
        Assert.Contains("skip-link", first.ClassList);
        Assert.Equal("#main-content", first.GetAttribute("href"));
        Assert.Equal("Skip to main content", first.TextContent.Trim());

        var main = cut.Find("main");
        Assert.Equal("main-content", main.Id);
        Assert.Equal("-1", main.GetAttribute("tabindex"));
    }

    [Fact]
    public void LayoutExposesOneNamedLandmarkOfEachKind()
    {
        var cut = RenderLayout();

        Assert.Single(cut.FindAll("main"));
        Assert.Equal("Main content", cut.Find("main").GetAttribute("aria-label"));
        Assert.Equal("Application navigation", Assert.Single(cut.FindAll("aside")).GetAttribute("aria-label"));
        Assert.Equal("Application toolbar", Assert.Single(cut.FindAll("header")).GetAttribute("aria-label"));
        var navigationNames = cut.FindAll("nav").Select(nav => nav.GetAttribute("aria-label")).ToList();
        Assert.Equal(["Primary navigation", "Quick actions"], navigationNames);
        Assert.Equal(navigationNames.Count, navigationNames.Distinct().Count());
    }

    [Fact]
    public void ToolbarOffersOnlyWorkingControls()
    {
        var cut = RenderLayout();

        Assert.Empty(cut.FindAll("input[type='search']"));
        Assert.Empty(cut.FindAll(".app-topbar input[disabled]"));
        Assert.Single(cut.FindAll(".app-topbar .theme-selector"));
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
