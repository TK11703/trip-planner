using Microsoft.Playwright;
using TripPlanner.E2E.Tests.Infrastructure;
using Xunit;

namespace TripPlanner.E2E.Tests;

/// <summary>Shell accessibility and token usage on the public pages (no sign-in needed).</summary>
[Trait("Category", "E2E")]
[Collection(BrowserFixture.CollectionName)]
public sealed class ShellAccessibilityTests(BrowserFixture browsers)
{
    private static readonly string[] Themes = ["light", "dark"];

    private const string ResolveTokenScript = """
        token => {
            const probe = document.createElement('span');
            probe.style.color = `var(${token})`;
            document.body.append(probe);
            const color = getComputedStyle(probe).color;
            probe.remove();
            return color;
        }
        """;

    private static async Task ApplyThemeAsync(IPage page, string theme)
    {
        await page.EvaluateAsync("mode => window.tripPlannerTheme.applyTheme(mode)", theme);
        await page.WaitForTimeoutAsync(300); // let the shell's short background transitions finish
    }

    [AppUnderTestFact]
    public async Task SkipLink_IsTheFirstTabStop_AndMovesFocusToThePageHeading()
    {
        var (context, page) = await browsers.NewPageAsync(ViewportScenario.Desktop);
        await using var _ = context;
        await page.GotoAsync(E2EEnvironment.Url("/about"));

        // Blazor focuses the page heading after load, so walk back through the tab order:
        // the skip link must be the very first stop, reached last when moving backwards.
        var reached = false;
        for (var i = 0; i < 20 && !reached; i++)
        {
            await page.Keyboard.PressAsync("Shift+Tab");
            reached = await page.EvaluateAsync<bool>("() => document.activeElement?.classList.contains('skip-link') === true");
        }

        Assert.True(reached, "The skip link was not reachable by moving backwards through the tab order.");
        var skip = page.Locator("a.skip-link");
        await page.WaitForTimeoutAsync(300); // the link slides in over a short transition
        await Assertions.Expect(skip).ToBeFocusedAsync();
        Assert.True(await skip.EvaluateAsync<double>("element => element.getBoundingClientRect().top") >= 0, "The skip link must be on screen when focused.");

        await page.Keyboard.PressAsync("Enter");

        // Focus moves once the router handles the in-page navigation, not synchronously.
        await page.WaitForFunctionAsync("() => document.activeElement?.tagName === 'H1'");
        Assert.Equal("H1", await page.EvaluateAsync<string>("() => document.activeElement.tagName"));
    }

    [AppUnderTestFact]
    public async Task ShellControls_ShowAFocusIndicatorOfAtLeastThreeToOne_InBothThemes()
    {
        var (context, page) = await browsers.NewPageAsync(ViewportScenario.Desktop);
        await using var _ = context;
        await page.GotoAsync(E2EEnvironment.Url("/about"));
        await page.Locator(".sidebar-responsive-ready").WaitForAsync(new() { State = WaitForSelectorState.Attached });

        foreach (var theme in Themes)
        {
            await ApplyThemeAsync(page, theme);
            await page.Keyboard.PressAsync("Tab"); // establishes keyboard modality so :focus-visible applies

            foreach (var selector in new[] { ".sidebar-toggle", ".sidebar-nav a.sidebar-link" })
            {
                await page.Locator(selector).First.FocusAsync();
                var ratio = await page.EvaluateAsync<double>("""
                    selector => {
                        const el = document.querySelector(selector);
                        const style = getComputedStyle(el);
                        const parse = value => (value.match(/[\d.]+/g) || []).slice(0, 3).map(Number);
                        const lum = ([r, g, b]) => {
                            const c = [r, g, b].map(v => { v /= 255; return v <= 0.03928 ? v / 12.92 : Math.pow((v + 0.055) / 1.055, 2.4); });
                            return 0.2126 * c[0] + 0.7152 * c[1] + 0.0722 * c[2];
                        };
                        // The ring is drawn offset from the control, so it sits on the surrounding surface.
                        let surface = el.parentElement;
                        let bg = [255, 255, 255];
                        while (surface) {
                            const value = getComputedStyle(surface).backgroundColor;
                            if (value && !value.startsWith('rgba(0, 0, 0, 0')) { bg = parse(value); break; }
                            surface = surface.parentElement;
                        }
                        if (parseFloat(style.outlineWidth) < 2 || style.outlineStyle === 'none') return 0;
                        const a = lum(parse(style.outlineColor)) + 0.05;
                        const b = lum(bg) + 0.05;
                        return Math.max(a, b) / Math.min(a, b);
                    }
                    """, selector);
                Assert.True(ratio >= 3, $"{selector} focus indicator was {ratio:0.00}:1 in {theme} (needs a 2px outline at 3:1).");
            }
        }
    }

    [AppUnderTestFact]
    public async Task Shell_UsesThePaletteTokens_InBothThemes()
    {
        var (context, page) = await browsers.NewPageAsync(ViewportScenario.Desktop);
        await using var _ = context;
        await page.GotoAsync(E2EEnvironment.Url("/about"));
        await page.Locator(".sidebar-responsive-ready").WaitForAsync(new() { State = WaitForSelectorState.Attached });

        foreach (var theme in Themes)
        {
            await ApplyThemeAsync(page, theme);
            Task<string> Token(string name) => page.EvaluateAsync<string>(ResolveTokenScript, name);
            Task<string> Bg(string selector) => page.Locator(selector).First.EvaluateAsync<string>("el => getComputedStyle(el).backgroundColor");

            Assert.Equal(await Token("--tp-nav-bg"), await Bg(".sidebar-shell"));
            Assert.Equal(await Token("--tp-surface-raised"), await Bg(".sidebar-brand"));
            Assert.Equal(await Token("--tp-nav-active-bg"), await Bg(".sidebar-link.active"));
            Assert.Equal(await Token("--tp-page"), await page.EvaluateAsync<string>("() => getComputedStyle(document.body).backgroundColor"));
            Assert.Equal("none", await page.EvaluateAsync<string>("() => getComputedStyle(document.body).backgroundImage"));
        }
    }

    [AppUnderTestTheory]
    [InlineData(320, 640)]
    [InlineData(360, 640)]
    [InlineData(768, 900)]
    [InlineData(1280, 800)]
    public async Task Chrome_CausesNoHorizontalOverflow_AndKeepsComfortableTargets(int width, int height)
    {
        var (context, page) = await browsers.NewPageAsync(new ViewportScenario("shell", width, height));
        await using var _ = context;

        foreach (var theme in Themes)
        {
            foreach (var path in new[] { "/", "/about", "/faq" })
            {
                await page.GotoAsync(E2EEnvironment.Url(path));
                await page.Locator(".sidebar-responsive-ready").WaitForAsync(new() { State = WaitForSelectorState.Attached });
                await ApplyThemeAsync(page, theme);

                Assert.True(
                    await page.EvaluateAsync<bool>("() => document.documentElement.scrollWidth <= window.innerWidth"),
                    $"{path} overflowed horizontally at {width}px in {theme}.");

                foreach (var selector in new[] { ".sidebar-toggle" })
                {
                    var box = await page.Locator(selector).First.BoundingBoxAsync();
                    Assert.NotNull(box);
                    Assert.True(box!.Height >= 44 - 0.5 && box.Width >= 44 - 0.5, $"{selector} was {box.Width}x{box.Height} at {width}px.");
                }
            }
        }
    }
}
