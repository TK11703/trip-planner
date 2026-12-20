using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using TripPlanner.Web.Components.Layout;
using TripPlanner.Web.Features.Navigation;
using TripPlanner.Web.Features.Notifications;

namespace TripPlanner.Web.Tests.Navigation;

/// <summary>The sidebar and the bar must mark the same destination for the same address (FR-017, SC-002).</summary>
public sealed class NavigationParityTests : BunitContext
{
    public static TheoryData<string, string> Addresses() => NavigationAddresses.AddressData();

    private IRenderedComponent<CascadingAuthenticationState> RenderBoth(string address)
    {
        Services.AddSingleton<INotificationApiClient>(new CountingNotifications());
        this.AddAuthorization().SetAuthorized("traveler@example.test");
        this.AddThemeServices();
        JSInterop.Mode = JSRuntimeMode.Loose;
        JSInterop.SetupModule("./js/sidebarNavigation.js").Mode = JSRuntimeMode.Loose;
        JSInterop.SetupModule("./js/quickNavigation.js").Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<ShellNavigationState>();
        Services.GetRequiredService<NavigationManager>().NavigateTo(address);

        return Render<CascadingAuthenticationState>(parameters => parameters.AddChildContent(builder =>
        {
            builder.OpenComponent<NavMenu>(0);
            builder.CloseComponent();
            builder.OpenComponent<QuickNav>(1);
            builder.CloseComponent();
        }));
    }

    // The tab the bar should mark for the item the sidebar marks (More for destinations without a tab, none for no item).
    private static QuickTab ExpectedTabFor(IRenderedComponent<CascadingAuthenticationState> cut)
    {
        var marked = cut.FindAll(".sidebar-nav a[aria-current='page']");
        Assert.True(marked.Count <= 1, "The sidebar marks more than one destination.");
        if (marked.Count == 0) return QuickTab.None;
        return marked[0].GetAttribute("href") switch
        {
            "/trips" => QuickTab.Trips,
            "/inbox/drafts" => QuickTab.Inbox,
            "/notifications" => QuickTab.Notifications,
            _ => QuickTab.More
        };
    }

    private static QuickTab BarTab(IRenderedComponent<CascadingAuthenticationState> cut)
    {
        var marked = cut.FindAll(".quick-nav [aria-current]");
        Assert.True(marked.Count <= 1, "The bar marks more than one tab.");
        if (marked.Count == 0) return QuickTab.None;
        return marked[0].Id == "quick-nav-more"
            ? QuickTab.More
            : marked[0].GetAttribute("href") switch
            {
                "/trips" => QuickTab.Trips,
                "/inbox/drafts" => QuickTab.Inbox,
                "/notifications" => QuickTab.Notifications,
                var other => throw new InvalidOperationException($"Unexpected marked tab {other}.")
            };
    }

    [Theory]
    [MemberData(nameof(Addresses))]
    public void BarMarksTheTabForTheItemTheSidebarMarks(string address, string expectedTab)
    {
        var cut = RenderBoth(address);

        cut.WaitForAssertion(() => Assert.Equal(ExpectedTabFor(cut), BarTab(cut)));
        Assert.Equal(Enum.Parse<QuickTab>(expectedTab), BarTab(cut));
    }

    [Fact]
    public void BothFollowLocationChangesTogether()
    {
        var cut = RenderBoth("/trips");
        var navigation = Services.GetRequiredService<NavigationManager>();

        foreach (var (address, tab) in NavigationAddresses.Addresses)
        {
            navigation.NavigateTo(address);
            cut.WaitForAssertion(() =>
            {
                Assert.Equal(tab, ExpectedTabFor(cut));
                Assert.Equal(tab, BarTab(cut));
            });
        }
    }
}
