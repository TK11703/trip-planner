using Microsoft.Playwright;
using TripPlanner.E2E.Tests.Infrastructure;
using Xunit;

namespace TripPlanner.E2E.Tests;

/// <summary>
/// Feature 048: the visitor hero and the signed-in dashboard on Home. Visitor cases need only the base URL. Signed-in cases need a
/// storage state and a seeded trip and skip without them (see <see cref="E2EEnvironment.SignedInSkipReason"/>).
///
/// The dashboard summary is requested by the Blazor circuit on the server, so a browser network log cannot see it. These tests
/// therefore assert that the browser itself never calls the API; the one-request guarantee is pinned by the component tests
/// (<c>DashboardViewStateTests</c>) and the endpoint tests.
/// </summary>
[Trait("Category", "E2E")]
[Collection(BrowserFixture.CollectionName)]
public sealed class DashboardTests(BrowserFixture browsers)
{
    private const string Headline = "Plan your next great trip before you pack.";

    private static readonly string[] ApiPaths = ["/api/dashboard", "/api/trips"];

    private async Task<(IBrowserContext Context, IPage Page, List<string> Requests)> OpenVisitorAsync(
        int width, int height = 800, string theme = "light")
    {
        var (context, page) = await browsers.NewPageAsync(new ViewportScenario($"visitor-{width}", width, height));
        var requests = new List<string>();
        page.Request += (_, request) => requests.Add(request.Url);
        await page.GotoAsync(E2EEnvironment.Url("/"));
        await page.Locator(".sidebar-responsive-ready").WaitForAsync(new() { State = WaitForSelectorState.Attached });
        await page.EvaluateAsync("mode => window.tripPlannerTheme.applyTheme(mode)", theme);
        return (context, page, requests);
    }

    private async Task<(IBrowserContext Context, IPage Page, List<string> Requests)> OpenSignedInAsync(
        int width, int height = 800, string theme = "light")
    {
        var (context, page) = await browsers.NewSignedInPageAsync(new ViewportScenario($"home-{width}", width, height));
        await context.AddCookiesAsync([new Cookie { Name = "tp-theme", Value = theme, Url = E2EEnvironment.BaseUrl! }]);
        await page.EmulateMediaAsync(new PageEmulateMediaOptions { ColorScheme = theme == "dark" ? ColorScheme.Dark : ColorScheme.Light });
        var requests = new List<string>();
        page.Request += (_, request) => requests.Add(request.Url);
        await page.GotoAsync(E2EEnvironment.Url("/"));
        await page.Locator(".sidebar-responsive-ready").WaitForAsync(new() { State = WaitForSelectorState.Attached });
        await page.Locator(".dash-loaded, [data-testid=dash-error]").First.WaitForAsync(new() { Timeout = 20_000 });
        return (context, page, requests);
    }

    private static Task<bool> NoSidewaysScrollAsync(IPage page)
        => page.EvaluateAsync<bool>("() => document.documentElement.scrollWidth <= window.innerWidth");

    private static Task Scale200PercentAsync(IPage page)
        => page.EvaluateAsync("() => { document.documentElement.style.fontSize = '200%'; }");

    private static async Task AssertBoxAtLeast44Async(ILocator locator, string what, int width)
    {
        var box = await locator.BoundingBoxAsync();
        Assert.NotNull(box);
        Assert.True(box!.Width >= 44 - 0.5 && box.Height >= 44 - 0.5, $"{what} is {box.Width} by {box.Height}px at {width}px.");
    }

    // ---- Visitor hero -------------------------------------------------------------------------------

    [AppUnderTestTheory]
    [InlineData(360, "light")]
    [InlineData(360, "dark")]
    [InlineData(1280, "light")]
    [InlineData(1280, "dark")]
    public async Task VisitorHero_HasOneHeadline_OneSentence_TwoActions_AndNoPhoto(int width, string theme)
    {
        var (context, page, requests) = await OpenVisitorAsync(width, theme: theme);
        await using var _ = context;

        await Assertions.Expect(page.Locator("h1")).ToHaveCountAsync(1);
        await Assertions.Expect(page.Locator("h1")).ToHaveTextAsync(Headline);
        await Assertions.Expect(page.Locator(".dash-hero-lead")).ToHaveCountAsync(1);

        var signIn = page.Locator(".dash-hero").GetByRole(AriaRole.Link, new() { Name = "Sign in", Exact = true });
        var how = page.Locator(".dash-hero").GetByRole(AriaRole.Link, new() { Name = "See how it works", Exact = true });
        await Assertions.Expect(signIn).ToBeVisibleAsync();
        await Assertions.Expect(how).ToBeVisibleAsync();
        await AssertBoxAtLeast44Async(signIn, "Sign in", width);
        await AssertBoxAtLeast44Async(how, "See how it works", width);

        await Assertions.Expect(page.Locator(".app-content img")).ToHaveCountAsync(0);
        var background = await page.Locator(".dash-hero").EvaluateAsync<string>("e => getComputedStyle(e).backgroundImage");
        Assert.Contains("gradient", background, StringComparison.Ordinal);
        Assert.DoesNotContain("url(", background, StringComparison.Ordinal);

        Assert.True(await NoSidewaysScrollAsync(page), $"The visitor page scrolls sideways at {width}px.");
        var leadSize = await page.Locator(".dash-hero-lead").EvaluateAsync<double>("e => parseFloat(getComputedStyle(e).fontSize)");
        Assert.True(leadSize >= 16, $"The supporting sentence is {leadSize}px.");

        Assert.DoesNotContain(requests, url => url.Contains("home-hero", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(requests, url => ApiPaths.Any(path => url.Contains(path, StringComparison.OrdinalIgnoreCase)));
    }

    [AppUnderTestFact]
    public async Task VisitorHero_NoPlanningTipsOrTransportCues_AndTheValueCardsFollowIt()
    {
        var (context, page, _) = await OpenVisitorAsync(1280);
        await using var __ = context;

        await Assertions.Expect(page.Locator(".planning-tip, .transport-cues, .hero-welcome")).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator(".app-content .row.g-3 .card")).ToHaveCountAsync(3);
        Assert.True(await page.EvaluateAsync<bool>(
            "() => document.querySelector('.dash-hero').getBoundingClientRect().bottom <= document.querySelector('.row.g-3 .card').getBoundingClientRect().top"));
    }

    [AppUnderTestTheory]
    [InlineData(360)]
    [InlineData(768)]
    [InlineData(991)]
    public async Task VisitorHero_StartsBelowTheFixedHamburger_WhereThePageHasNoHeaderBand(int width)
    {
        var (context, page, _) = await OpenVisitorAsync(width);
        await using var __ = context;

        var toggle = await page.Locator(".sidebar-toggle").BoundingBoxAsync();
        var hero = await page.Locator(".dash-hero").BoundingBoxAsync();
        Assert.NotNull(toggle);
        Assert.NotNull(hero);
        Assert.True(hero!.Y >= toggle!.Y + toggle.Height, $"The hero (top {hero.Y}) sits under the hamburger (bottom {toggle.Y + toggle.Height}) at {width}px.");
    }

    [AppUnderTestFact]
    public async Task VisitorHero_WithForcedColors_KeepsABorder_AndDropsTheContour()
    {
        var (context, page, _) = await OpenVisitorAsync(1280);
        await using var __ = context;
        await page.EmulateMediaAsync(new PageEmulateMediaOptions { ForcedColors = ForcedColors.Active });

        var hero = page.Locator(".dash-hero");
        Assert.NotEqual("none", await hero.EvaluateAsync<string>("e => getComputedStyle(e).borderTopStyle"));
        Assert.True(await hero.EvaluateAsync<double>("e => parseFloat(getComputedStyle(e).borderTopWidth)") > 0);
        Assert.Equal("none", await hero.EvaluateAsync<string>("e => getComputedStyle(e).backgroundImage"));
    }

    [AppUnderTestFact]
    public async Task VisitorHero_WithReducedMotion_HasNoTransitionTime()
    {
        var (context, page, _) = await OpenVisitorAsync(1280);
        await using var __ = context;
        await page.EmulateMediaAsync(new PageEmulateMediaOptions { ReducedMotion = ReducedMotion.Reduce });

        var longest = await page.Locator(".dash-hero, .dash-hero .btn").EvaluateAllAsync<double>(
            "els => Math.max(...els.map(e => Math.max(...getComputedStyle(e).transitionDuration.split(',').map(s => parseFloat(s) * (s.trim().endsWith('ms') ? 1 : 1000)))))");
        Assert.True(longest <= 1, $"A hero transition lasts {longest}ms with reduced motion.");
    }

    [AppUnderTestFact]
    public async Task VisitorHero_AtTwoHundredPercentText_ClipsNothingAndNeverScrollsSideways()
    {
        var (context, page, _) = await OpenVisitorAsync(320, 640);
        await using var __ = context;
        await Scale200PercentAsync(page);

        Assert.True(await NoSidewaysScrollAsync(page), "The visitor page scrolls sideways at 200% text and 320px.");
        Assert.True(await page.EvaluateAsync<bool>("""
            () => {
                const hero = document.querySelector('.dash-hero').getBoundingClientRect();
                return [...document.querySelectorAll('.dash-hero *')].every(e => {
                    const r = e.getBoundingClientRect();
                    return r.left >= hero.left - 1 && r.right <= hero.right + 1;
                });
            }
            """), "Something in the hero leaves its box at 200% text.");
    }

    // ---- Signed in: structure and shell fit ---------------------------------------------------------

    [SignedInAppUnderTestFact]
    public async Task SignedInHome_HasOneHomeHeading_AWelcome_AndNoHeroTipsOrValueCards()
    {
        var (context, page, _) = await OpenSignedInAsync(1280);
        await using var __ = context;

        await Assertions.Expect(page.Locator("h1")).ToHaveCountAsync(1);
        await Assertions.Expect(page.Locator("h1")).ToHaveTextAsync("Home");
        await Assertions.Expect(page.Locator(".entry-page-greeting")).ToContainTextAsync("Welcome");
        await Assertions.Expect(page.Locator(".dash-now, .dash-error")).Not.ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator(".dash-hero, .planning-tip, .hero-welcome")).ToHaveCountAsync(0);
        await Assertions.Expect(page.GetByText("Your trips stay yours")).ToHaveCountAsync(0);
        await Assertions.Expect(page.GetByText("Recent trips")).ToHaveCountAsync(0);
    }

    [SignedInAppUnderTestTheory]
    [InlineData(320)]
    [InlineData(360)]
    [InlineData(390)]
    [InlineData(1280)]
    public async Task SignedInHome_NeverScrollsSideways_AlsoAtTwoHundredPercentText(int width)
    {
        var (context, page, _) = await OpenSignedInAsync(width);
        await using var __ = context;

        Assert.True(await NoSidewaysScrollAsync(page), $"Home scrolls sideways at {width}px.");
        await Scale200PercentAsync(page);
        Assert.True(await NoSidewaysScrollAsync(page), $"Home scrolls sideways at {width}px and 200% text.");
    }

    [SignedInAppUnderTestFact]
    public async Task SignedInHome_ShowsTheNowCardsKeyPartsInTheFirstScreen_At360By640()
    {
        var (context, page, _) = await OpenSignedInAsync(360, 640);
        await using var __ = context;

        if (await page.Locator(".dash-now:not(.dash-now-empty)").CountAsync() == 0)
        {
            return; // No trip in progress or coming up for this account: the empty prompt is covered by the component tests.
        }

        foreach (var selector in new[] { ".dash-now-name", ".dash-status", ".dash-nextup-item", "a.dash-open" })
        {
            var box = await page.Locator(selector).First.BoundingBoxAsync();
            Assert.NotNull(box);
            Assert.True(box!.Y >= 0 && box.Y + box.Height <= 640, $"{selector} is not inside the first 640px (top {box.Y}, height {box.Height}).");
        }
    }

    [SignedInAppUnderTestFact]
    public async Task SignedInHome_LastElementClearsTheBottomBar_At360()
    {
        var (context, page, _) = await OpenSignedInAsync(360, 640);
        await using var __ = context;

        await page.EvaluateAsync("() => window.scrollTo(0, document.documentElement.scrollHeight)");
        var clears = await page.EvaluateAsync<bool>("""
            () => {
                const bar = document.querySelector('#quick-nav').getBoundingClientRect();
                const last = [...document.querySelectorAll('.app-content > *')].pop().getBoundingClientRect();
                return last.bottom <= bar.top + 0.5;
            }
            """);
        Assert.True(clears, "The last element of Home sits under the bottom bar after scrolling to the end.");
    }

    [SignedInAppUnderTestTheory]
    [InlineData(768)]
    [InlineData(992)]
    [InlineData(1280)]
    public async Task SignedInHome_SitsBesideTheSidebarWithoutOverlap(int width)
    {
        var (context, page, _) = await OpenSignedInAsync(width);
        await using var __ = context;

        Assert.True(await page.EvaluateAsync<bool>("""
            () => {
                const sidebar = document.querySelector('.sidebar-shell').getBoundingClientRect();
                const main = document.querySelector('main.app-main').getBoundingClientRect();
                return sidebar.right <= main.left + 0.5 && document.documentElement.scrollWidth <= window.innerWidth;
            }
            """), $"Home overlaps the sidebar at {width}px.");
    }

    // ---- Signed in: rail and strip ------------------------------------------------------------------

    [SignedInAppUnderTestFact]
    public async Task Rail_IsAKeyboardStop_AndAFocusedCardIsFullyInsideIt_At360()
    {
        var (context, page, _) = await OpenSignedInAsync(360, 800);
        await using var __ = context;

        var rail = page.Locator(".dash-rail");
        if (await rail.CountAsync() == 0)
        {
            return; // The account has no other trips, so there is no rail to focus.
        }

        Assert.Equal("0", await rail.GetAttributeAsync("tabindex"));
        for (var i = 0; i < 40; i++)
        {
            await page.Keyboard.PressAsync("Tab");
            if (await page.EvaluateAsync<bool>("() => !!document.activeElement?.closest('.dash-rail-item')"))
            {
                break;
            }
        }

        Assert.True(await page.EvaluateAsync<bool>("""
            () => {
                const card = document.activeElement.closest('.dash-rail-item').getBoundingClientRect();
                const rail = document.querySelector('.dash-rail').getBoundingClientRect();
                return card.left >= rail.left - 1 && card.right <= rail.right + 1;
            }
            """), "A card focused with Tab is not fully inside the rail's visible box.");
        Assert.True(await NoSidewaysScrollAsync(page), "Focusing a card made the page scroll sideways.");
        await Assertions.Expect(page.Locator(".dash-rail a.dash-all-trips")).ToHaveCountAsync(0);
    }

    [SignedInAppUnderTestTheory]
    [InlineData(768, 2)]
    [InlineData(992, 3)]
    public async Task Rail_BecomesAGridWithTwoThenThreeColumns(int width, int columns)
    {
        var (context, page, _) = await OpenSignedInAsync(width);
        await using var __ = context;

        var list = page.Locator(".dash-rail-list");
        if (await list.CountAsync() == 0)
        {
            return;
        }

        var tracks = await list.EvaluateAsync<int>("e => getComputedStyle(e).gridTemplateColumns.split(' ').length");
        Assert.Equal(columns, tracks);
    }

    [SignedInAppUnderTestTheory]
    [InlineData(360, "false")]
    [InlineData(1280, "true")]
    public async Task AttentionStrip_StartsCollapsedOnAPhone_ExpandedOnADesktop_AndTheToggleWorksFromTheKeyboard(int width, string expected)
    {
        var (context, page, _) = await OpenSignedInAsync(width);
        await using var __ = context;

        var toggle = page.Locator("button.dash-attention-toggle");
        if (await toggle.CountAsync() == 0)
        {
            return; // Fewer than two attention rows for this account.
        }

        await Assertions.Expect(toggle).ToHaveAttributeAsync("aria-expanded", expected);
        await toggle.FocusAsync();
        var flipped = expected == "true" ? "false" : "true";
        await page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(toggle).ToHaveAttributeAsync("aria-expanded", flipped);
        await page.Keyboard.PressAsync("Space");
        await Assertions.Expect(toggle).ToHaveAttributeAsync("aria-expanded", expected);
    }

    [SignedInAppUnderTestFact]
    public async Task Browser_NeverCallsTheApiDirectly()
    {
        var (context, page, requests) = await OpenSignedInAsync(1280);
        await using var __ = context;

        Assert.DoesNotContain(requests, url => ApiPaths.Any(path => url.Contains(path, StringComparison.OrdinalIgnoreCase)));
        Assert.DoesNotContain(requests, url => url.Contains("/api/inbox", StringComparison.OrdinalIgnoreCase));
    }

    // ---- Signed in: targets and conditions ----------------------------------------------------------

    [SignedInAppUnderTestTheory]
    [InlineData(320)]
    [InlineData(360)]
    [InlineData(390)]
    [InlineData(1280)]
    public async Task DashboardActionsRowsTogglesAndCards_AreAtLeast44By44(int width)
    {
        var (context, page, _) = await OpenSignedInAsync(width);
        await using var __ = context;

        var boxes = await page.Locator(
            ".dash a.dash-open, .dash a.dash-add, .dash a.dash-plan, .dash .dash-attention-row, .dash .dash-attention-toggle, .dash a.dash-all-trips, .dash .dash-rail-item .trip-card")
            .EvaluateAllAsync<double[][]>("els => els.filter(e => e.offsetParent !== null).map(e => { const r = e.getBoundingClientRect(); return [r.width, r.height]; })");
        Assert.All(boxes, box => Assert.True(box[0] >= 44 - 0.5 && box[1] >= 44 - 0.5, $"A dashboard target is {box[0]} by {box[1]}px at {width}px."));
    }

    [SignedInAppUnderTestFact]
    public async Task WithForcedColors_TheNowCardAndStripKeepABorder_AndTheProgressIsDistinguishable()
    {
        var (context, page, _) = await OpenSignedInAsync(1280);
        await using var __ = context;
        await page.EmulateMediaAsync(new PageEmulateMediaOptions { ForcedColors = ForcedColors.Active });

        foreach (var selector in new[] { ".dash-now", ".dash-attention" })
        {
            var element = page.Locator(selector).First;
            if (await element.CountAsync() == 0)
            {
                continue;
            }

            Assert.NotEqual("none", await element.EvaluateAsync<string>("e => getComputedStyle(e).borderTopStyle"));
            Assert.Equal("none", await element.EvaluateAsync<string>("e => getComputedStyle(e).backgroundImage"));
        }

        var fill = page.Locator(".dash-progress-fill");
        if (await fill.CountAsync() > 0)
        {
            var track = await page.Locator(".dash-progress").EvaluateAsync<string>("e => getComputedStyle(e).borderTopColor");
            var fillColor = await fill.EvaluateAsync<string>("e => getComputedStyle(e).backgroundColor");
            Assert.NotEqual(track, fillColor);
        }
    }

    [SignedInAppUnderTestFact]
    public async Task WithReducedMotion_TheRailDoesNotSmoothScroll_AndNothingAnimates()
    {
        var (context, page, _) = await OpenSignedInAsync(360);
        await using var __ = context;
        await page.EmulateMediaAsync(new PageEmulateMediaOptions { ReducedMotion = ReducedMotion.Reduce });

        var rail = page.Locator(".dash-rail");
        if (await rail.CountAsync() > 0)
        {
            Assert.Equal("auto", await rail.EvaluateAsync<string>("e => getComputedStyle(e).scrollBehavior"));
        }

        var animating = await page.Locator(".dash *").EvaluateAllAsync<int>(
            "els => els.filter(e => { const s = getComputedStyle(e); return s.animationName !== 'none' || s.transitionDuration.split(',').some(d => parseFloat(d) * (d.trim().endsWith('ms') ? 1 : 1000) > 1); }).length");
        Assert.Equal(0, animating);
    }

    [SignedInAppUnderTestFact]
    public async Task AtTwoHundredPercentText_And320px_NothingInTheDashboardOverlapsOrLeavesItsCard()
    {
        var (context, page, _) = await OpenSignedInAsync(320, 640);
        await using var __ = context;
        await Scale200PercentAsync(page);

        Assert.True(await NoSidewaysScrollAsync(page), "Home scrolls sideways at 200% text and 320px.");
        Assert.True(await page.EvaluateAsync<bool>("""
            () => {
                const now = document.querySelector('.dash-now');
                if (!now) { return true; }
                const box = now.getBoundingClientRect();
                return [...now.querySelectorAll('*')].every(e => {
                    const r = e.getBoundingClientRect();
                    return r.width === 0 || (r.left >= box.left - 1 && r.right <= box.right + 1);
                });
            }
            """), "Something in the Now card leaves its box at 200% text.");
    }
}
