using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using TripPlanner.Contracts.Notifications;
using TripPlanner.Web.Components.Layout;
using TripPlanner.Web.Components.Shared;
using TripPlanner.Web.Features.Navigation;
using TripPlanner.Web.Features.Notifications;

namespace TripPlanner.Web.Tests.Navigation;

public sealed class QuickNavRenderingTests : BunitContext
{
    private BunitJSModuleInterop? _quickNavModule;
    private ControllableAuthenticationStateProvider? _auth;

    private ShellNavigationState Configure(bool signedIn = true, INotificationApiClient? notifications = null)
    {
        Services.AddSingleton(notifications ?? new CountingNotifications());
        var auth = this.AddAuthorization();
        if (signedIn) auth.SetAuthorized("traveler@example.test");
        else auth.SetNotAuthorized();
        Services.AddSingleton<AuthenticationStateProvider>(_auth = new ControllableAuthenticationStateProvider(signedIn));
        this.AddThemeServices();
        JSInterop.Mode = JSRuntimeMode.Loose;
        JSInterop.SetupModule("./js/sidebarNavigation.js").Mode = JSRuntimeMode.Loose;
        _quickNavModule = JSInterop.SetupModule("./js/quickNavigation.js");
        _quickNavModule.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<ShellNavigationState>();
        return Services.GetRequiredService<ShellNavigationState>();
    }

    private IRenderedComponent<QuickNav> RenderBar(string? address = null)
    {
        if (address is not null) Services.GetRequiredService<NavigationManager>().NavigateTo(address);
        return Render<QuickNav>();
    }

    private IRenderedComponent<CascadingAuthenticationState> RenderSidebarAndBar()
        => Render<CascadingAuthenticationState>(parameters => parameters.AddChildContent(builder =>
        {
            builder.OpenComponent<NavMenu>(0);
            builder.CloseComponent();
            builder.OpenComponent<QuickNav>(1);
            builder.CloseComponent();
        }));

    private static string Normalize(string text) => Regex.Replace(text, @"\s+", " ").Trim();

    // A small accessible-name computation: visible text of the content, skipping aria-hidden parts.
    private static string AccessibleName(INode node) => Normalize(string.Join(" ", node.ChildNodes.Select(child => child switch
    {
        IElement element when element.GetAttribute("aria-hidden") == "true" => string.Empty,
        IElement element => AccessibleName(element),
        _ => child.TextContent
    })));

    [Fact]
    public void ShowsFiveTabsInOrderWithTheSidebarsLabelsHrefsAndIcons()
    {
        Configure();

        var cut = RenderBar();

        var tabs = cut.FindAll(".quick-nav-tab");
        Assert.Equal(["Trips", "Inbox", "New Trip", "Notifications", "More"], tabs.Select(tab => Normalize(tab.QuerySelector(".quick-nav-label")!.TextContent)));
        Assert.Equal(
            NavigationCatalog.Quick.Select(item => item.Href),
            tabs.Take(4).Select(tab => tab.GetAttribute("href")));
        Assert.Equal(["/trips", "/inbox/drafts", "/trips/new?returnUrl=%2Ftrips", "/notifications"], tabs.Take(4).Select(tab => tab.GetAttribute("href")));
        Assert.Equal("BUTTON", tabs[4].TagName);
        Assert.Null(tabs[4].GetAttribute("href"));

        var icons = new[] { "trip", "inbox", "add", "notification", "menu" };
        for (var index = 0; index < icons.Length; index++)
        {
            var expected = Render<ActionIcon>(parameters => parameters
                .Add(icon => icon.Name, icons[index])
                .Add(icon => icon.CssClass, "quick-nav-icon")).Markup;
            Assert.Equal(Normalize(expected), Normalize(tabs[index].QuerySelector("svg")!.OuterHtml));
        }
    }

    [Fact]
    public void NavIsNamedQuickNavigationAndHiddenFromTabletsAndPrint()
    {
        Configure();

        var cut = RenderBar();

        var nav = cut.Find("nav");
        Assert.Equal("Quick navigation", nav.GetAttribute("aria-label"));
        Assert.Equal("quick-nav", nav.Id);
        Assert.Contains("d-md-none", nav.ClassList);
        Assert.Contains("d-print-none", nav.ClassList);
        Assert.Single(cut.FindAll("nav"));
    }

    [Fact]
    public void NewTripIsThePrimaryTabAndEveryLabelIsPartOfItsAccessibleNameWithNoTitle()
    {
        Configure();

        var cut = RenderBar();

        Assert.Contains("quick-nav-primary", cut.Find("a[href^='/trips/new']").ClassList);
        Assert.Single(cut.FindAll(".quick-nav-primary"));
        foreach (var tab in cut.FindAll(".quick-nav-tab"))
        {
            var label = Normalize(tab.QuerySelector(".quick-nav-label")!.TextContent);
            Assert.Contains(label, AccessibleName(tab), StringComparison.Ordinal);
            Assert.Null(tab.GetAttribute("title"));
            Assert.Null(tab.GetAttribute("aria-label"));
            Assert.NotNull(tab.QuerySelector("svg[aria-hidden='true']"));
        }
    }

    [Fact]
    public void IdsAreUniqueAndMoreControlsTheExistingDrawer()
    {
        Configure();

        var cut = RenderBar();

        var ids = cut.FindAll("[id]").Select(element => element.Id).ToList();
        Assert.Equal(ids.Count, ids.Distinct().Count());
        var more = cut.Find("#quick-nav-more");
        Assert.Equal("sidebar-content", more.GetAttribute("aria-controls"));
        Assert.Equal("button", more.GetAttribute("type"));
        Assert.Equal("More", AccessibleName(more));
    }

    // ---- Unread badge --------------------------------------------------------------------

    [Theory]
    [InlineData(0, false, null)]
    [InlineData(7, true, "7")]
    [InlineData(99, true, "99")]
    [InlineData(125, true, "99+")]
    public void BadgeShowsTheCappedSharedCountAndIsAbsentAtZero(int unread, bool shown, string? text)
    {
        var state = Configure();
        state.SetUnreadCount(unread);

        var cut = RenderBar();

        var badges = cut.FindAll(".quick-nav-badge");
        Assert.Equal(shown, badges.Count == 1);
        if (!shown) return;
        Assert.Equal(text, badges[0].TextContent);
        Assert.Equal("true", badges[0].GetAttribute("aria-hidden"));
        Assert.Equal($"Notifications {text} total", AccessibleName(cut.Find("a[href='/notifications']")));
    }

    [Fact]
    public void BadgeFollowsTheSharedCountWithoutAnotherRequest()
    {
        var notifications = new CountingNotifications(3);
        var state = Configure(notifications: notifications);
        var cut = RenderBar();
        Assert.Empty(cut.FindAll(".quick-nav-badge"));

        state.SetUnreadCount(4);
        cut.WaitForAssertion(() => Assert.Equal("4", cut.Find(".quick-nav-badge").TextContent));
        state.SetUnreadCount(0);
        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll(".quick-nav-badge")));

        Assert.Equal(0, notifications.RequestCount);
    }

    [Fact]
    public void SidebarAndBarTogetherMakeExactlyOneCountRequestAndAgreeOnTheNumber()
    {
        var notifications = new CountingNotifications(125);
        Configure(notifications: notifications);

        var cut = RenderSidebarAndBar();

        cut.WaitForAssertion(() => Assert.Equal("99+", cut.Find(".quick-nav-badge").TextContent));
        Assert.Equal("99+", cut.Find(".sidebar-nav .notification-badge").TextContent);
        Assert.Equal(1, notifications.RequestCount);
    }

    [Fact]
    public void FailedCountLeavesNoBadgeAndTheBarStillWorks()
    {
        Configure(notifications: new CountingNotifications(37, new HttpRequestException("offline")));

        var cut = RenderSidebarAndBar();

        cut.WaitForAssertion(() => Assert.Equal(5, cut.FindAll(".quick-nav-tab").Count));
        Assert.Empty(cut.FindAll(".quick-nav-badge"));
    }

    // ---- Current tab ---------------------------------------------------------------------

    [Theory]
    [InlineData("/trips/new?returnUrl=%2Ftrips", "Trips")]
    [InlineData("/trips/abc/legs/new", "Trips")]
    [InlineData("/inbox/drafts", "Inbox")]
    [InlineData("/inbox/history", "Inbox")]
    [InlineData("/notifications", "Notifications")]
    public void LinkTabIsMarkedForItsFamily(string address, string label)
    {
        Configure();

        var cut = RenderBar(address);

        var current = Assert.Single(cut.FindAll("[aria-current]"));
        Assert.Equal("page", current.GetAttribute("aria-current"));
        Assert.Equal(label, Normalize(current.QuerySelector(".quick-nav-label")!.TextContent));
    }

    [Theory]
    [InlineData("/favorites")]
    [InlineData("/favorites/new?returnUrl=%2Ffavorites")]
    [InlineData("/currency-converter")]
    [InlineData("/faq")]
    [InlineData("/about")]
    [InlineData("/profile")]
    public void MoreIsMarkedForFamiliesWithoutATab(string address)
    {
        Configure();

        var cut = RenderBar(address);

        var current = Assert.Single(cut.FindAll("[aria-current]"));
        Assert.Equal("quick-nav-more", current.Id);
        Assert.Equal("true", current.GetAttribute("aria-current"));
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/shared")]
    [InlineData("/not-found")]
    [InlineData("/Trips")]
    public void NoTabIsMarkedWhereTheSidebarMarksNothing(string address)
    {
        Configure();

        var cut = RenderBar(address);

        Assert.Empty(cut.FindAll("[aria-current]"));
    }

    [Fact]
    public void NewTripIsNeverMarkedAndTheMarkFollowsLocationChanges()
    {
        Configure();
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/trips");
        var cut = RenderSidebarAndBar();

        foreach (var (address, label) in new[] { ("/trips/new?returnUrl=%2Ftrips", "Trips"), ("/inbox/drafts", "Inbox"), ("/profile", "More"), ("/notifications", "Notifications") })
        {
            navigation.NavigateTo(address);
            cut.WaitForAssertion(() =>
            {
                var current = Assert.Single(cut.FindAll(".quick-nav [aria-current]"));
                Assert.Equal(label, Normalize(current.QuerySelector(".quick-nav-label")!.TextContent));
                Assert.Empty(cut.FindAll(".quick-nav-primary[aria-current]"));
            });
        }
    }

    // ---- Measured height -----------------------------------------------------------------------

    [Fact]
    public async Task ObservesItsOwnHeightOnceAndReleasesTheModuleOnDispose()
    {
        var state = Configure();
        var cut = RenderBar();
        cut.WaitForAssertion(() => _quickNavModule!.VerifyInvoke("observe", 1));

        state.SetUnreadCount(3);
        cut.WaitForAssertion(() => Assert.Equal("3", cut.Find(".quick-nav-badge").TextContent));
        _quickNavModule!.VerifyInvoke("observe", 1);

        await DisposeComponentsAsync();

        _quickNavModule!.VerifyInvoke("dispose", 1);
    }

    // ---- More and the drawer ---------------------------------------------------------------

    [Fact]
    public void MoreIsPendingUntilTheDrawerIsReadyAndThenRequestsAToggle()
    {
        var state = Configure();
        var toggles = 0;
        state.DrawerToggleRequested += () => toggles++;
        var cut = RenderBar();
        var more = cut.Find("#quick-nav-more");
        Assert.Equal("true", more.GetAttribute("aria-disabled"));

        more.Click();
        Assert.Equal(0, toggles);

        state.SetDrawerReady(true);
        cut.WaitForAssertion(() => Assert.Null(cut.Find("#quick-nav-more").GetAttribute("aria-disabled")));
        cut.Find("#quick-nav-more").Click();
        Assert.Equal(1, toggles);
    }

    [Fact]
    public void MoreExpandedStateAndInertFollowTheDrawer()
    {
        var state = Configure();
        state.SetDrawerReady(true);
        var cut = RenderBar();
        Assert.Equal("false", cut.Find("#quick-nav-more").GetAttribute("aria-expanded"));
        Assert.False(cut.Find("nav").HasAttribute("inert"));

        state.SetDrawerOpen(true);
        cut.WaitForAssertion(() =>
        {
            Assert.Equal("true", cut.Find("#quick-nav-more").GetAttribute("aria-expanded"));
            Assert.True(cut.Find("nav").HasAttribute("inert"));
        });

        state.SetDrawerOpen(false);
        cut.WaitForAssertion(() =>
        {
            Assert.Equal("false", cut.Find("#quick-nav-more").GetAttribute("aria-expanded"));
            Assert.False(cut.Find("nav").HasAttribute("inert"));
        });
    }

    // ---- Visitors -------------------------------------------------------------------------------

    [Fact]
    public void VisitorGetsNoBarAndNoCountRequest()
    {
        var notifications = new CountingNotifications(5);
        Configure(signedIn: false, notifications: notifications);

        var cut = RenderSidebarAndBar();

        Assert.Empty(cut.FindAll(".quick-nav"));
        Assert.Empty(cut.FindAll("nav[aria-label='Quick navigation']"));
        Assert.Equal(0, notifications.RequestCount);
        Assert.Empty(_quickNavModule!.Invocations);
    }

    [Fact]
    public void BarAppearsAfterSignInAndDisappearsAfterSignOutWithNoStaleBadge()
    {
        var state = Configure(signedIn: false);
        var cut = RenderBar();
        Assert.Empty(cut.FindAll("#quick-nav"));

        state.SetUnreadCount(4);
        _auth!.Set(signedIn: true);
        cut.WaitForAssertion(() => Assert.Equal("4", cut.Find("#quick-nav .quick-nav-badge").TextContent));
        cut.WaitForAssertion(() => _quickNavModule!.VerifyInvoke("observe", 1));

        state.SetUnreadCount(0);
        _auth.Set(signedIn: false);
        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll("#quick-nav")));
        cut.WaitForAssertion(() => _quickNavModule!.VerifyInvoke("dispose", 1));
        Assert.Empty(cut.FindAll(".quick-nav-badge"));
    }
}