using Microsoft.Playwright;
using TripPlanner.E2E.Tests.Infrastructure;
using Xunit;

namespace TripPlanner.E2E.Tests;

[Trait("Category", "E2E")]
[Collection(BrowserFixture.CollectionName)]
public sealed class SidebarChromeRegressionTests(BrowserFixture browsers)
{
    [AppUnderTestFact]
    public async Task DirectLoadsAndNewTabsKeepBreadcrumbsInTheFirstPageHeaderAndUseNormalAncestorAnchors()
    {
        var (context, page) = await browsers.NewPageAsync(ViewportScenario.Desktop);
        await using var _ = context;

        await page.GotoAsync(E2EEnvironment.Url("/about"), new PageGotoOptions
        {
            WaitUntil = WaitUntilState.DOMContentLoaded
        });
        await AssertBreadcrumbStartsContentAsync(page, "About");
        await AssertHomeBreadcrumbIsNormalAnchorAsync(page);

        var newTab = await context.NewPageAsync();
        await newTab.GotoAsync(E2EEnvironment.Url("/faq"), new PageGotoOptions
        {
            WaitUntil = WaitUntilState.DOMContentLoaded
        });
        await AssertBreadcrumbStartsContentAsync(newTab, "FAQ");
        await AssertHomeBreadcrumbIsNormalAnchorAsync(newTab);
    }

    [AppUnderTestFact]
    public async Task StandardPageRemainsChromeFreeWhenEmulatedForPrint()
    {
        var (context, page) = await browsers.NewPageAsync(ViewportScenario.Phone);
        await using var _ = context;

        await page.GotoAsync(E2EEnvironment.Url("/about"), new PageGotoOptions
        {
            WaitUntil = WaitUntilState.DOMContentLoaded
        });
        await page.Locator(".sidebar-responsive-ready").WaitForAsync(new() { State = WaitForSelectorState.Attached });
        await page.Locator(".sidebar-toggle").ClickAsync();
        await page.Locator("#sidebar-content[role='dialog']").WaitForAsync();
        await page.EmulateMediaAsync(new PageEmulateMediaOptions { Media = Media.Print });

        Assert.Equal("none", await page.Locator(".sidebar-shell").EvaluateAsync<string>(
            "element => getComputedStyle(element).display"));
        Assert.Equal("none", await page.Locator(".sidebar-backdrop").EvaluateAsync<string>(
            "element => getComputedStyle(element).display"));
        Assert.Equal("block", await page.Locator(".app-shell").EvaluateAsync<string>(
            "element => getComputedStyle(element).display"));
        var appShellWidth = await page.Locator(".app-shell").EvaluateAsync<double>(
            "element => parseFloat(getComputedStyle(element).width)");
        var viewportWidth = await page.EvaluateAsync<double>("() => window.innerWidth");
        Assert.Equal(viewportWidth, appShellWidth);
        await AssertBreadcrumbStartsContentAsync(page, "About");
    }

    private static async Task AssertBreadcrumbStartsContentAsync(IPage page, string currentPage)
    {
        var content = page.Locator("main.app-main .app-content");
        // The decorative strip comes first, then the heading.
        Assert.Equal("entry-page-strip",
            await content.EvaluateAsync<string>("element => element.firstElementChild?.className"));
        Assert.Equal("entry-page-heading",
            await content.EvaluateAsync<string>("element => element.firstElementChild?.nextElementSibling?.className"));
        await Assertions.Expect(content.Locator("header.entry-page-heading > .entry-page-intro > h1"))
            .ToHaveTextAsync(currentPage);
        await Assertions.Expect(content.Locator("header.entry-page-heading > nav[aria-label='Breadcrumb']"))
            .ToBeVisibleAsync();
        await Assertions.Expect(content.GetByRole(AriaRole.Navigation, new() { Name = "Breadcrumb" }))
            .ToBeVisibleAsync();
        await Assertions.Expect(content.GetByRole(AriaRole.Navigation, new() { Name = "Breadcrumb" })
                .GetByText(currentPage, new() { Exact = true }))
            .ToBeVisibleAsync();
    }

    [AppUnderTestTheory]
    [InlineData(1200, 800)]
    [InlineData(360, 640)]
    public async Task HomeHeroSpansTheContentAreaLikeThePageHeader(int width, int height)
    {
        // The visitor hero (.dash-hero) is the page's first block: it fills the content column and never overflows.
        // Visitor Home has no page header or planning tips by design (feature 048), so neither is measured.
        var (context, page) = await browsers.NewPageAsync(new ViewportScenario("home-hero", width, height));
        await using var _ = context;

        await page.GotoAsync(E2EEnvironment.Url("/"));
        await page.Locator(".sidebar-responsive-ready").WaitForAsync(new() { State = WaitForSelectorState.Attached });

        foreach (var theme in new[] { "light", "dark" })
        {
            await page.EvaluateAsync("mode => window.tripPlannerTheme.applyTheme(mode)", theme);
            Assert.True(await page.EvaluateAsync<bool>("""
                () => {
                    const hero = document.querySelector('.dash-hero').getBoundingClientRect();
                    const content = document.querySelector('.app-content');
                    const rect = content.getBoundingClientRect();
                    const style = getComputedStyle(content);
                    const left = rect.left + parseFloat(style.paddingLeft) + parseFloat(style.borderLeftWidth);
                    const right = rect.right - parseFloat(style.paddingRight) - parseFloat(style.borderRightWidth);
                    return Math.abs(hero.left - left) < 1
                        && Math.abs(hero.right - right) < 1
                        && Math.abs(hero.width - (right - left)) < 1
                        && document.documentElement.scrollWidth <= window.innerWidth;
                }
                """));
        }
    }

    [AppUnderTestTheory]
    [InlineData(1200, 800)]
    [InlineData(360, 640)]
    public async Task AboutTermsSpanBothColumnsBelowAllFourFeatures(int width, int height)
    {
        var (context, page) = await browsers.NewPageAsync(new ViewportScenario("about-terms", width, height));
        await using var _ = context;

        await page.GotoAsync(E2EEnvironment.Url("/about"));
        await page.Locator(".sidebar-responsive-ready").WaitForAsync(new() { State = WaitForSelectorState.Attached });

        Assert.True(await page.EvaluateAsync<bool>("""
            () => {
                const features = [...document.querySelectorAll('.app-content .row > .col-md-6 > .card')];
                const terms = document.querySelector('section[aria-labelledby="about-terms-heading"]')
                    .getBoundingClientRect();
                const rects = features.map(element => element.getBoundingClientRect());
                const left = Math.min(...rects.map(rect => rect.left));
                const right = Math.max(...rects.map(rect => rect.right));
                const bottom = Math.max(...rects.map(rect => rect.bottom));
                return features.length === 4
                    && Math.abs(terms.left - left) < 1
                    && Math.abs(terms.right - right) < 1
                    && terms.top > bottom
                    && (window.innerWidth < 768
                        || (Math.abs(rects[0].top - rects[1].top) < 1
                            && Math.abs(rects[2].top - rects[3].top) < 1
                            && rects[2].top > rects[0].bottom))
                    && document.documentElement.scrollWidth <= window.innerWidth;
            }
            """));
    }

    [AppUnderTestTheory]
    [InlineData(1200, 360)]
    [InlineData(360, 640)]
    public async Task PageHeaderIsInlineContent_AndASlimStripAppearsOnceItScrollsAway(int width, int height)
    {
        var (context, page) = await browsers.NewPageAsync(new ViewportScenario("header", width, height));
        await using var _ = context;

        foreach (var theme in new[] { "light", "dark" })
        {
            // Visitor Home ("/") is not listed: its h1 is the hero headline, not a page header (feature 048; see DashboardTests).
            foreach (var (path, title) in new[] { ("/about", "About"), ("/faq", "FAQ"), ("/not-found", "Not Found"), ("/Error", "Error") })
            {
                await page.GotoAsync(E2EEnvironment.Url(path));
                await page.Locator(".sidebar-responsive-ready").WaitForAsync(new() { State = WaitForSelectorState.Attached });
                await page.EvaluateAsync("mode => window.tripPlannerTheme.applyTheme(mode)", theme);
                await page.EvaluateAsync("() => window.scrollTo(0, 0)");
                var header = page.Locator(".entry-page-heading");
                await Assertions.Expect(header.Locator("h1")).ToHaveTextAsync(title);
                Assert.Equal("24px", await header.Locator("h1").EvaluateAsync<string>("element => getComputedStyle(element).fontSize"));
                Assert.Equal("none", await header.Locator("h1").EvaluateAsync<string>("element => getComputedStyle(element).textTransform"));
                Assert.Equal("static", await header.EvaluateAsync<string>("element => getComputedStyle(element).position"));
                // Not a bar: no fill and no border of its own.
                Assert.Equal("rgba(0, 0, 0, 0)", await header.EvaluateAsync<string>("element => getComputedStyle(element).backgroundColor"));
                Assert.Equal("0px", await header.EvaluateAsync<string>("element => getComputedStyle(element).borderBottomWidth"));
                var misaligned = await page.EvaluateAsync<string[]>("""
                    () => {
                        const header = document.querySelector('.entry-page-heading');
                        const main = document.querySelector('.app-main').getBoundingClientRect();
                        const content = document.querySelector('.app-content');
                        const gutter = parseFloat(getComputedStyle(content).paddingLeft);
                        const icon = header.querySelector('.entry-page-icon svg').getBoundingClientRect();
                        const title = header.querySelector('h1').getBoundingClientRect();
                        const nav = header.querySelector('.entry-breadcrumb');
                        const navShown = !!nav && getComputedStyle(nav).display !== 'none';
                        const checks = {
                            // The first block of the content is the (hidden) strip, then the heading.
                            stripFirst: content.firstElementChild.className.startsWith('entry-page-strip') && content.firstElementChild.nextElementSibling === header,
                            // From 768px to 991px the heading clears the fixed hamburger; elsewhere it starts at the content gutter.
                            startsAtGutter: (window.innerWidth >= 768 && window.innerWidth < 992) || Math.abs(icon.left - (main.x + gutter)) < 1,
                            titleBesideIcon: title.left > icon.right && Math.abs(title.top + 4 - icon.top) < 12,
                            crumbAboveTitle: !navShown || nav.getBoundingClientRect().bottom <= title.top + 1,
                            crumbLeftAligned: !navShown || Math.abs(nav.getBoundingClientRect().left - icon.left) < 1,
                            noOverflow: document.documentElement.scrollWidth <= window.innerWidth
                        };
                        return Object.keys(checks).filter(key => !checks[key]);
                    }
                    """);
                Assert.True(misaligned.Length == 0, $"{path} ({theme}, {width}px): {string.Join(", ", misaligned)}");
                Assert.Equal("hidden", await page.Locator(".entry-page-strip").EvaluateAsync<string>("element => getComputedStyle(element).visibility"));
            }

            await page.GotoAsync(E2EEnvironment.Url("/faq"));
            await page.Locator(".sidebar-responsive-ready").WaitForAsync(new() { State = WaitForSelectorState.Attached });
            await page.EvaluateAsync("mode => window.tripPlannerTheme.applyTheme(mode)", theme);
            await page.EvaluateAsync("() => window.scrollTo(0, 300)");
            await page.WaitForFunctionAsync("() => document.documentElement.dataset.headerStrip === 'on'");
            var strip = page.Locator(".entry-page-strip");
            await Assertions.Expect(strip).ToBeVisibleAsync();
            await page.WaitForTimeoutAsync(400);
            var measured = await strip.EvaluateAsync<System.Text.Json.JsonElement>("""
                element => {
                    const r = element.getBoundingClientRect();
                    const bg = getComputedStyle(element).backgroundColor;
                    // The sidebar fill: the first non-transparent background at or above the navigation.
                    let side = document.querySelector('.sidebar-nav');
                    while (side && getComputedStyle(side).backgroundColor === 'rgba(0, 0, 0, 0)') side = side.parentElement;
                    return { top: r.top, height: r.height, bg, sidebarBg: side ? getComputedStyle(side).backgroundColor : null, hidden: element.getAttribute('aria-hidden'), position: getComputedStyle(element).position };
                }
                """);
            Assert.InRange(measured.GetProperty("top").GetDouble(), -0.5, 0.5);
            Assert.InRange(measured.GetProperty("height").GetDouble(), 43.5, 44.5);
            Assert.Equal("sticky", measured.GetProperty("position").GetString());
            Assert.Equal("true", measured.GetProperty("hidden").GetString());
            if (width >= 992)
            {
                Assert.NotEqual(measured.GetProperty("sidebarBg").GetString(), measured.GetProperty("bg").GetString());
            }

            await page.EvaluateAsync("() => window.scrollTo(0, 0)");
            await page.WaitForFunctionAsync("() => !document.documentElement.dataset.headerStrip");
        }
    }
    [AppUnderTestFact]
    public async Task BreadcrumbIsHiddenOnAPhone_AndTheTitleKeepsTheWholeWidth()
    {
        var (context, page) = await browsers.NewPageAsync(new ViewportScenario("breadcrumb-phone", 360, 640));
        await using var _ = context;

        await page.GotoAsync(E2EEnvironment.Url("/about"));
        await page.Locator(".sidebar-responsive-ready").WaitForAsync(new() { State = WaitForSelectorState.Attached });
        Assert.Equal("none", await page.Locator(".entry-breadcrumb").EvaluateAsync<string>("element => getComputedStyle(element).display"));
        var title = await page.Locator(".entry-page-heading h1").EvaluateAsync<double[]>("e => [e.scrollWidth, e.clientWidth]");
        Assert.True(title[0] <= title[1], "The phone title is clipped.");
    }

    [AppUnderTestTheory]
    [InlineData(1200, 360)]
    public async Task BreadcrumbUsesOneTextColorSpacedChevronsAndHoverAndFocusHighlight(int width, int height)
    {
        var (context, page) = await browsers.NewPageAsync(new ViewportScenario("breadcrumb", width, height));
        await using var _ = context;

        foreach (var theme in new[] { "light", "dark" })
        {
            await page.GotoAsync(E2EEnvironment.Url("/about"));
            await page.EvaluateAsync("mode => window.tripPlannerTheme.applyTheme(mode)", theme);
            await page.Mouse.MoveAsync(0, 0);
            var home = page.Locator(".entry-breadcrumb a");
            var current = page.Locator(".entry-breadcrumb .breadcrumb-item.active");
            var baseColor = await current.EvaluateAsync<string>("element => getComputedStyle(element).color");
            Assert.Equal(baseColor, await home.EvaluateAsync<string>("element => getComputedStyle(element).color"));
            Assert.Equal(baseColor, await current.EvaluateAsync<string>("element => getComputedStyle(element, '::before').color"));
            Assert.Equal("\">\"", await current.EvaluateAsync<string>("element => getComputedStyle(element, '::before').content"));
            Assert.Equal("8px", await current.EvaluateAsync<string>("element => getComputedStyle(element).paddingLeft"));
            Assert.Equal("8px", await current.EvaluateAsync<string>("element => getComputedStyle(element, '::before').paddingRight"));
            Assert.Equal("none", await home.EvaluateAsync<string>("element => getComputedStyle(element).textDecorationLine"));

            await home.HoverAsync();
            var highlightColor = await home.EvaluateAsync<string>("element => getComputedStyle(element).color");
            Assert.NotEqual(baseColor, highlightColor);
            Assert.Contains("underline", await home.EvaluateAsync<string>("element => getComputedStyle(element).textDecorationLine"));
            Assert.NotEqual("rgba(0, 0, 0, 0)", await home.EvaluateAsync<string>("element => getComputedStyle(element).backgroundColor"));
            Assert.Equal(baseColor, await current.EvaluateAsync<string>("element => getComputedStyle(element).color"));

            await page.Mouse.MoveAsync(0, 0);
            await home.FocusAsync();
            await Assertions.Expect(home).ToBeFocusedAsync();
            Assert.Equal(highlightColor, await home.EvaluateAsync<string>("element => getComputedStyle(element).color"));
            Assert.Contains("underline", await home.EvaluateAsync<string>("element => getComputedStyle(element).textDecorationLine"));
            Assert.Equal("/", await home.GetAttributeAsync("href"));
            Assert.Equal("page", await current.GetAttributeAsync("aria-current"));
        }
    }

    [AppUnderTestFact]
    public async Task PrimaryButtonsUseTheLogoBrandInBothThemes()
    {
        var (context, page) = await browsers.NewPageAsync(ViewportScenario.Desktop);
        await using var _ = context;
        await page.GotoAsync(E2EEnvironment.Url("/about"));
        await page.EvaluateAsync("""
            () => {
                const button = document.createElement('button');
                button.id = 'primary-color-check';
                button.className = 'btn btn-primary';
                button.textContent = 'Primary color check';
                button.style.cssText = 'position:fixed;bottom:1rem;right:1rem;z-index:2000';
                document.body.append(button);
            }
            """);

        var button = page.Locator("#primary-color-check");
        foreach (var theme in new[] { "light", "dark" })
        {
            await page.EvaluateAsync("mode => window.tripPlannerTheme.applyTheme(mode)", theme);
            await page.Mouse.MoveAsync(0, 0);
            await page.WaitForTimeoutAsync(200);
            var brand = await button.EvaluateAsync<string>("element => getComputedStyle(element).backgroundColor");
            Assert.NotEqual("rgba(0, 0, 0, 0)", brand);
            // --tp-on-primary: white on the Day pine green, deep forest on the lighter Night mint.
            var expectedLabel = theme == "dark" ? "rgb(8, 35, 26)" : "rgb(255, 255, 255)";
            Assert.Equal(expectedLabel, await button.EvaluateAsync<string>("element => getComputedStyle(element).color"));

            await button.HoverAsync();
            await page.WaitForTimeoutAsync(200);
            var hover = await button.EvaluateAsync<string>("element => getComputedStyle(element).backgroundColor");
            Assert.NotEqual(brand, hover);
        }
    }

    private static async Task AssertHomeBreadcrumbIsNormalAnchorAsync(IPage page)
    {
        var home = page.Locator("nav[aria-label='Breadcrumb'] a").First;
        Assert.Equal("A", await home.EvaluateAsync<string>("element => element.tagName"));
        Assert.Equal("/", await home.GetAttributeAsync("href"));
        Assert.Null(await home.GetAttributeAsync("onclick"));
    }
}
