using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using TripPlanner.Contracts.Notifications;
using TripPlanner.Web.Components.Layout;
using TripPlanner.Web.Features.Notifications;

namespace TripPlanner.Web.Tests.Navigation;

public sealed class FooterlessLayoutTests : BunitContext
{
    [Fact]
    public void StandardLayoutHasNoFooterAndKeepsHelpLinksInNavigation()
    {
        Services.AddSingleton<INotificationApiClient>(new NoopNotifications());
        Services.AddScoped<TripPlanner.Web.Features.Navigation.ShellNavigationState>();
        Services.AddSingleton<TripPlanner.Web.Features.Feedback.IFeedbackService, TripPlanner.Web.Features.Feedback.FeedbackService>();
        this.AddAuthorization().SetNotAuthorized();
        this.AddThemeServices();
        JSInterop.Mode = JSRuntimeMode.Loose;
        JSInterop.SetupModule("./js/sidebarNavigation.js").Mode = JSRuntimeMode.Loose;
        JSInterop.SetupModule("./js/quickNavigation.js").Mode = JSRuntimeMode.Loose;

        var cut = Render<CascadingAuthenticationState>(parameters => parameters.AddChildContent<MainLayout>());

        Assert.Empty(cut.FindAll("footer"));
        Assert.DoesNotContain("©", cut.Markup, StringComparison.Ordinal);
        Assert.DoesNotContain("&copy;", cut.Markup, StringComparison.Ordinal);
        Assert.Contains("href=\"/faq\"", cut.Markup);
        Assert.Contains("href=\"/about\"", cut.Markup);
        Assert.Empty(cut.FindAll("[aria-label='Theme preference']"));
    }

    [Fact]
    public void DedicatedPrintLayoutRendersOnlyItsPrintShellAndBody()
    {
        var cut = Render<PrintLayout>(parameters => parameters.Add(
            layout => layout.Body,
            builder => builder.AddMarkupContent(0, "<p>Printable itinerary</p>")));

        Assert.Single(cut.FindAll("main.tp-print-shell"));
        Assert.Contains("Printable itinerary", cut.Markup, StringComparison.Ordinal);
        Assert.Empty(cut.FindAll(".sidebar-shell"));
        Assert.Empty(cut.FindAll("footer"));
        Assert.Empty(cut.FindAll(".trip-chat-activator"));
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
