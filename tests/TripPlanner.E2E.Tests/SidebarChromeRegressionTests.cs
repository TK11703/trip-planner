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
        Assert.Equal("none", await page.Locator(".app-topbar").EvaluateAsync<string>(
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
        Assert.Equal("entry-page-heading",
            await content.EvaluateAsync<string>("element => element.firstElementChild?.className"));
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
        var (context, page) = await browsers.NewPageAsync(new ViewportScenario("home-hero", width, height));
        await using var _ = context;

        await page.GotoAsync(E2EEnvironment.Url("/"));
        await page.Locator(".sidebar-responsive-ready").WaitForAsync(new() { State = WaitForSelectorState.Attached });

        foreach (var theme in new[] { "light", "dark" })
        {
            await page.EvaluateAsync("mode => window.tripPlannerTheme.applyTheme(mode)", theme);
            Assert.True(await page.EvaluateAsync<bool>("""
                () => {
                    const hero = document.querySelector('.hero-welcome').getBoundingClientRect();
                    const header = document.querySelector('.entry-page-heading').getBoundingClientRect();
                    const main = document.querySelector('.app-main').getBoundingClientRect();
                    const tips = document.querySelector('[aria-labelledby="planning-tips-heading"]').getBoundingClientRect();
                    return Math.abs(hero.left - header.left) < 1
                        && Math.abs(hero.right - header.right) < 1
                        && Math.abs(hero.width - main.width) < 1
                        && tips.left > hero.left && tips.right < hero.right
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
    public async Task PageHeaderIsFortyPixelsFlushFullWidthAndScrollsAway(int width, int height)
    {
        var (context, page) = await browsers.NewPageAsync(new ViewportScenario("header", width, height));
        await using var _ = context;

        foreach (var theme in new[] { "light", "dark" })
        {
            foreach (var (path, title) in new[] { ("/", "Home"), ("/about", "About"), ("/faq", "FAQ"), ("/not-found", "Not Found"), ("/Error", "Error") })
            {
                await page.GotoAsync(E2EEnvironment.Url(path));
                await page.Locator(".sidebar-responsive-ready").WaitForAsync(new() { State = WaitForSelectorState.Attached });
                await page.EvaluateAsync("mode => window.tripPlannerTheme.applyTheme(mode)", theme);
                await page.EvaluateAsync("() => window.scrollTo(0, 0)");
                var header = page.Locator(".entry-page-heading");
                await Assertions.Expect(header.Locator("h1")).ToHaveTextAsync(title);
                Assert.Equal("14px", await header.Locator("h1").EvaluateAsync<string>("element => getComputedStyle(element).fontSize"));
                Assert.Equal("uppercase", await header.Locator("h1").EvaluateAsync<string>("element => getComputedStyle(element).textTransform"));
                Assert.Equal(40, await header.EvaluateAsync<double>("element => element.getBoundingClientRect().height"));
                Assert.Equal("static", await header.EvaluateAsync<string>("element => getComputedStyle(element).position"));
                Assert.True(await page.EvaluateAsync<bool>("""
                    () => {
                        const header = document.querySelector('.entry-page-heading');
                        const rect = header.getBoundingClientRect();
                        const main = document.querySelector('.app-main').getBoundingClientRect();
                        const toolbar = document.querySelector('.app-topbar').getBoundingClientRect();
                        const intro = header.querySelector('.entry-page-intro').getBoundingClientRect();
                        const icon = header.querySelector('.entry-page-icon svg').getBoundingClientRect();
                        const title = header.querySelector('h1').getBoundingClientRect();
                        const centerY = rect.top + rect.height / 2;
                        const nav = header.querySelector('.entry-breadcrumb').getBoundingClientRect();
                        const last = header.querySelector('.breadcrumb-item:last-child').getBoundingClientRect();
                        return Math.abs(rect.x - main.x) < 1 && Math.abs(rect.width - main.width) < 1
                            && Math.abs(rect.top - toolbar.bottom) < 1
                            && Math.abs(intro.width - nav.width) < 1
                            && Math.abs(icon.top + icon.height / 2 - centerY) < 1
                            && Math.abs(title.top + title.height / 2 - centerY) < 1
                            && Math.abs(intro.right - nav.left) < 1
                            && Math.abs(last.right - nav.right) < 1
                            && document.documentElement.scrollWidth <= window.innerWidth;
                    }
                    """));
            }

            await page.GotoAsync(E2EEnvironment.Url("/faq"));
            await page.EvaluateAsync("mode => window.tripPlannerTheme.applyTheme(mode)", theme);
            await page.EvaluateAsync("() => window.scrollTo(0, 200)");
            await page.WaitForFunctionAsync("() => document.querySelector('.entry-page-heading').getBoundingClientRect().bottom < 0");
            Assert.Equal(0, await page.Locator(".app-topbar").EvaluateAsync<double>("element => element.getBoundingClientRect().top"));
        }
    }

    [AppUnderTestTheory]
    [InlineData(1200, 360)]
    [InlineData(360, 640)]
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
    public async Task PrimaryButtonsAndToolbarActionsUseTheLogoBrandInBothThemes()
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
        var toggle = page.Locator(".sidebar-toggle");
        foreach (var theme in new[] { "light", "dark" })
        {
            await page.EvaluateAsync("mode => window.tripPlannerTheme.applyTheme(mode)", theme);
            await page.Mouse.MoveAsync(0, 0);
            await page.WaitForTimeoutAsync(200);
            var brand = await toggle.EvaluateAsync<string>("element => getComputedStyle(element).backgroundColor");
            Assert.NotEqual("rgba(0, 0, 0, 0)", brand);
            // --tp-on-primary: white on the Day teal, near-black on the brighter Night mint.
            var expectedLabel = theme == "dark" ? "rgb(6, 32, 27)" : "rgb(255, 255, 255)";
            Assert.Equal(expectedLabel, await toggle.EvaluateAsync<string>("element => getComputedStyle(element).color"));

            await toggle.HoverAsync();
            await page.WaitForTimeoutAsync(200);
            var hover = await toggle.EvaluateAsync<string>("element => getComputedStyle(element).backgroundColor");
            Assert.NotEqual(brand, hover);
        }
    }

    [AppUnderTestTheory]
    [InlineData(1200, 800)]
    [InlineData(360, 640)]
    public async Task ToolbarSignInIconAlignsWithTheVisibleText(int width, int height)
    {
        var (context, page) = await browsers.NewPageAsync(new ViewportScenario("sign-in", width, height));
        await using var _ = context;
        await page.GotoAsync(E2EEnvironment.Url("/"));
        await page.Locator(".sidebar-responsive-ready").WaitForAsync(new() { State = WaitForSelectorState.Attached });

        var signIn = page.Locator(".app-topbar .topbar-sign-in");
        await Assertions.Expect(signIn).ToHaveAccessibleNameAsync("Sign in");
        await Assertions.Expect(signIn).ToHaveAttributeAsync("href", "MicrosoftIdentity/Account/SignIn");
        foreach (var theme in new[] { "light", "dark" })
        {
            await page.EvaluateAsync("mode => window.tripPlannerTheme.applyTheme(mode)", theme);
            var offset = await signIn.EvaluateAsync<double>("""
                button => {
                    const icon = button.querySelector('svg').getBoundingClientRect();
                    const label = button.querySelector('.topbar-sign-in-content > span');
                    const font = getComputedStyle(label);
                    const canvas = document.createElement('canvas').getContext('2d');
                    canvas.font = `${font.fontWeight} ${font.fontSize} ${font.fontFamily}`;
                    const cap = canvas.measureText('H');
                    const range = document.createRange();
                    range.selectNodeContents(label);
                    const baseline = range.getBoundingClientRect().top + cap.fontBoundingBoxAscent;
                    return Math.abs(icon.top + icon.height / 2
                        - (baseline - cap.actualBoundingBoxAscent / 2));
                }
                """);
            Assert.True(offset <= .75, $"Sign-in icon was {offset}px away from the text's cap-height center in {theme} theme at {width}px.");
            var size = await signIn.BoundingBoxAsync();
            Assert.NotNull(size);
            Assert.True(size.Height >= 44);
            Assert.True(size.Width >= 44);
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
