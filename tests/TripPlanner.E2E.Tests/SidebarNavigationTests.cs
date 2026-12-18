using Microsoft.Playwright;
using TripPlanner.E2E.Tests.Infrastructure;
using Xunit;

namespace TripPlanner.E2E.Tests;

[Collection(BrowserFixture.CollectionName)]
public sealed class SidebarNavigationTests(BrowserFixture browsers)
{
    [AppUnderTestFact]
    public async Task ActiveDestinationFollowsEnhancedNavigationAndHistoryWithoutReloading()
    {
        var (context, page) = await browsers.NewPageAsync(ViewportScenario.Desktop);
        await using var _ = context;

        await page.GotoAsync(E2EEnvironment.Url("/"));
        await page.Locator(".sidebar-responsive-ready").WaitForAsync(new() { State = WaitForSelectorState.Attached });
        await Assertions.Expect(page.Locator(".topbar-search, .app-topbar input[type='search']")).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator(".app-topbar .theme-selector")).ToBeVisibleAsync();
        var documentId = await page.EvaluateAsync<string>(
            "() => window.sidebarNavigationTestDocument = crypto.randomUUID()");

        foreach (var destination in new[] { "/about", "/faq", "/" })
        {
            await page.Locator($".sidebar-nav a[href='{destination}']").ClickAsync();
            await page.WaitForURLAsync(E2EEnvironment.Url(destination));
            await Assertions.Expect(page.Locator(".sidebar-nav a[aria-current='page']"))
                .ToHaveAttributeAsync("href", destination);
            await Assertions.Expect(page.Locator(".sidebar-link.active"))
                .ToHaveAttributeAsync("href", destination);
            Assert.Equal(documentId, await page.EvaluateAsync<string>(
                "() => window.sidebarNavigationTestDocument"));
        }

        await page.GoBackAsync();
        await page.WaitForURLAsync(E2EEnvironment.Url("/faq"));
        await Assertions.Expect(page.Locator(".sidebar-link.active[aria-current='page']"))
            .ToHaveAttributeAsync("href", "/faq");
        Assert.Equal(documentId, await page.EvaluateAsync<string>(
            "() => window.sidebarNavigationTestDocument"));

        await page.GoForwardAsync();
        await page.WaitForURLAsync(E2EEnvironment.Url("/"));
        await Assertions.Expect(page.Locator(".sidebar-link.active[aria-current='page']"))
            .ToHaveAttributeAsync("href", "/");
        Assert.Equal(documentId, await page.EvaluateAsync<string>(
            "() => window.sidebarNavigationTestDocument"));
    }

    [AppUnderTestFact]
    public async Task NarrowDrawerSupportsEscapeFocusRestorationAndDoesNotOverflowTheViewport()
    {
        var (context, page) = await browsers.NewPageAsync(new ViewportScenario("phone", 360, 800));
        try
        {
            await page.GotoAsync(E2EEnvironment.Url("/"));
            await page.Locator(".sidebar-responsive-ready").WaitForAsync(new() { State = WaitForSelectorState.Attached });
            await page.WaitForFunctionAsync("() => document.documentElement.scrollWidth <= window.innerWidth");

            var opener = page.Locator(".sidebar-toggle");
            var mainWidth = await page.Locator(".app-main").EvaluateAsync<double>("element => element.getBoundingClientRect().width");
            await opener.ClickAsync();
            var dialog = page.Locator("#sidebar-content[role='dialog'][aria-modal='true']");
            await dialog.WaitForAsync();
            Assert.Equal(mainWidth, await page.Locator(".app-main").EvaluateAsync<double>("element => element.getBoundingClientRect().width"));
            Assert.True(await page.Locator(".app-main").EvaluateAsync<bool>("element => element.inert"));
            Assert.True(await page.Locator(".app-topbar").EvaluateAsync<bool>("element => element.inert"));
            Assert.True(await page.Locator("#sidebar-content").EvaluateAsync<bool>("element => getComputedStyle(element).overflowY == 'auto'"));
            Assert.True(await page.Locator("#sidebar-content").EvaluateAsync<bool>("element => element.getBoundingClientRect().height <= window.innerHeight"));
            await page.Locator("#sidebar-content a[href='/about']").FocusAsync();
            await page.Keyboard.PressAsync("Tab");
            Assert.Equal("Trip Planner home",
                await page.EvaluateAsync<string>("() => document.activeElement.getAttribute('aria-label')"));

            await page.Keyboard.PressAsync("Escape");
            await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Hidden });
            await AssertOpenerFocusedAsync(page);

            await opener.ClickAsync();
            await dialog.WaitForAsync();
            await page.Locator(".sidebar-backdrop").ClickAsync(new LocatorClickOptions
            {
                Position = new Position { X = 340, Y = 300 }
            });
            await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Hidden });
            await AssertOpenerFocusedAsync(page);

            await opener.ClickAsync();
            await dialog.WaitForAsync();
            await page.Locator(".sidebar-close").ClickAsync();
            await dialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Hidden });
            await AssertOpenerFocusedAsync(page);

            await opener.ClickAsync();
            await dialog.WaitForAsync();
            var faqLink = page.Locator("#sidebar-content a[href='/faq']");
            await faqLink.ClickAsync();
            await page.WaitForURLAsync("**/faq");
            var mainText = await page.Locator(".app-main").InnerTextAsync();
            Assert.True(mainText.Contains("Frequently asked questions", StringComparison.Ordinal),
                $"Expected the FAQ route content after navigation. URL: {page.Url}. Main content: {mainText}");
            var destinationHeading = page.GetByRole(AriaRole.Heading, new() { Name = "FAQ", Exact = true, Level = 1 });
            await destinationHeading.WaitForAsync();
            await Assertions.Expect(destinationHeading).ToBeFocusedAsync();
            Assert.Equal("H1", await page.EvaluateAsync<string>("() => document.activeElement.tagName"));
            Assert.True(await page.EvaluateAsync<bool>("() => document.documentElement.scrollWidth <= window.innerWidth"));
        }
        finally
        {
            await context.CloseAsync();
        }
    }

    [AppUnderTestFact]
    public async Task ShortDrawerScrollsToEveryDestinationAtPhoneAndTabletWidths()
    {
        var (context, page) = await browsers.NewPageAsync(new ViewportScenario("short-phone", 360, 280));
        await using var _ = context;

        await page.GotoAsync(E2EEnvironment.Url("/"));
        await page.Locator(".sidebar-responsive-ready").WaitForAsync(new() { State = WaitForSelectorState.Attached });
        await page.Locator(".sidebar-toggle").ClickAsync();
        await page.Locator("#sidebar-content[role='dialog']").WaitForAsync();

        var content = page.Locator("#sidebar-content");
        var finalDestination = content.Locator("a[href='/about']");
        await finalDestination.ScrollIntoViewIfNeededAsync();
        await Assertions.Expect(finalDestination).ToBeVisibleAsync();
        Assert.True(await content.EvaluateAsync<double>("element => element.scrollTop") > 0);

        await page.SetViewportSizeAsync(768, 600);
        await page.WaitForFunctionAsync("() => document.documentElement.scrollWidth <= window.innerWidth");
        Assert.True(await page.EvaluateAsync<bool>("() => document.documentElement.scrollWidth <= window.innerWidth"));
        Assert.True(await content.EvaluateAsync<bool>("element => getComputedStyle(element).overflowY === 'auto'"));
    }

    private static async Task AssertOpenerFocusedAsync(IPage page)
    {
        await page.WaitForFunctionAsync(
            "() => document.activeElement?.getAttribute('aria-label') === 'Open navigation'");
        Assert.Equal("Open navigation",
            await page.EvaluateAsync<string>("() => document.activeElement.getAttribute('aria-label')"));
        Assert.False(await page.Locator(".app-topbar").EvaluateAsync<bool>("element => element.inert"));
    }

    [AppUnderTestFact]
    public async Task DesktopCollapseReclaimsContentWidthAndViewportCrossingClosesTheDrawer()
    {
        var (context, page) = await browsers.NewPageAsync(new ViewportScenario("desktop", 1440, 900));
        try
        {
            await page.GotoAsync(E2EEnvironment.Url("/"));
            await page.Locator(".sidebar-responsive-ready").WaitForAsync(new() { State = WaitForSelectorState.Attached });
            var main = page.Locator(".app-main");
            var expandedWidth = await main.EvaluateAsync<double>("element => element.getBoundingClientRect().width");
            var expandedSidebarWidth = await page.Locator(".sidebar-shell").EvaluateAsync<double>("element => element.getBoundingClientRect().width");

            var toggle = page.Locator(".sidebar-toggle");
            await toggle.ClickAsync();
            await page.Locator(".sidebar-collapsed").WaitForAsync();
            var collapsedWidth = await main.EvaluateAsync<double>("element => element.getBoundingClientRect().width");
            var compactSidebarWidth = await page.Locator(".sidebar-shell").EvaluateAsync<double>("element => element.getBoundingClientRect().width");
            Assert.InRange(compactSidebarWidth, 64, 80);
            Assert.Equal(expandedSidebarWidth - compactSidebarWidth, collapsedWidth - expandedWidth, 1);
            await Assertions.Expect(page.Locator(".sidebar-nav a[href='/about']")).ToBeVisibleAsync();
            await Assertions.Expect(page.Locator(".sidebar-nav a[href='/about'] .sidebar-link-label")).ToBeHiddenAsync();
            Assert.Equal(compactSidebarWidth,
                await page.Locator(".app-topbar").EvaluateAsync<double>("element => element.getBoundingClientRect().left"), 1);
            await page.Locator(".sidebar-nav a[href='/about']").ClickAsync();
            await page.WaitForURLAsync(E2EEnvironment.Url("/about"));
            await Assertions.Expect(page.Locator(".sidebar-link.active")).ToHaveAttributeAsync("href", "/about");
            await Assertions.Expect(page.Locator(".sidebar-collapsed")).ToBeVisibleAsync();
            await toggle.ClickAsync();
            await page.Locator(".sidebar-expanded").WaitForAsync();

            await page.SetViewportSizeAsync(768, 360);
            await toggle.ClickAsync();
            await page.Locator("#sidebar-content[role='dialog']").WaitForAsync();
            await page.SetViewportSizeAsync(1200, 800);
            await page.Locator("#sidebar-content[role='dialog']")
                .WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Hidden });
            Assert.Equal("true", await page.Locator(".sidebar-toggle").GetAttributeAsync("aria-expanded"));
        }
        finally
        {
            await context.CloseAsync();
        }
    }

    [AppUnderTestFact]
    public async Task TopbarStaysFixedAndMobileContentUsesTheFullWidthInBothThemes()
    {
        var (context, page) = await browsers.NewPageAsync(new ViewportScenario("short-desktop", 1200, 360));
        await using var _ = context;
        await page.GotoAsync(E2EEnvironment.Url("/faq"));
        await page.Locator(".sidebar-responsive-ready").WaitForAsync(new() { State = WaitForSelectorState.Attached });
        await page.EvaluateAsync("() => window.scrollTo(0, document.body.scrollHeight)");

        Assert.True(await page.EvaluateAsync<double>("() => window.scrollY") > 0);
        Assert.Equal(0, await page.Locator(".app-topbar").EvaluateAsync<double>("element => element.getBoundingClientRect().top"));
        Assert.Equal("fixed", await page.Locator(".app-topbar").EvaluateAsync<string>("element => getComputedStyle(element).position"));

        await page.SetViewportSizeAsync(360, 800);
        foreach (var theme in new[] { "light", "dark" })
        {
            await page.EvaluateAsync("mode => window.tripPlannerTheme.applyTheme(mode)", theme);
            await page.WaitForFunctionAsync("() => document.documentElement.scrollWidth <= window.innerWidth");
            Assert.Equal(360, await page.Locator(".app-main").EvaluateAsync<double>("element => element.getBoundingClientRect().width"));
            await Assertions.Expect(page.Locator(".app-topbar .sidebar-toggle")).ToBeVisibleAsync();
            await Assertions.Expect(page.Locator(".topbar-search, .app-topbar input[type='search']")).ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator(".app-topbar .theme-selector")).ToBeVisibleAsync();
            await Assertions.Expect(page.Locator(".app-topbar a[href='MicrosoftIdentity/Account/SignIn']")).ToBeVisibleAsync();
        }

        await page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        Assert.Equal("0s", await page.Locator(".sidebar-toggle")
            .EvaluateAsync<string>("element => getComputedStyle(element).transitionDuration"));
    }
}
