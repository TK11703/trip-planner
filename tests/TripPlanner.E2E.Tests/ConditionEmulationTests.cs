using Microsoft.Playwright;
using TripPlanner.E2E.Tests.Infrastructure;
using Xunit;

namespace TripPlanner.E2E.Tests;

/// <summary>Reduced motion, forced colors, reflow, target size, and keyboard-only operation on the public screens.</summary>
[Trait("Category", "E2E")]
[Collection(BrowserFixture.CollectionName)]
public sealed class ConditionEmulationTests(BrowserFixture browsers)
{
    public static TheoryData<string, string> Screens() => KeyScreens.PublicRoutes();

    [AppUnderTestTheory]
    [MemberData(nameof(Screens))]
    public async Task ReducedMotion_LeavesNoTransitionLongerThanOneMillisecond(string name, string path)
    {
        var (context, page) = await browsers.NewPageAsync(ViewportScenario.Desktop);
        await using var _ = context;
        await page.EmulateMediaAsync(new PageEmulateMediaOptions { ReducedMotion = ReducedMotion.Reduce });
        await page.GotoAsync(E2EEnvironment.Url(path));
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var slowest = await page.EvaluateAsync<double>("""
            () => {
                const toSeconds = value => value.split(',').map(part => {
                    const text = part.trim();
                    return text.endsWith('ms') ? parseFloat(text) / 1000 : parseFloat(text);
                });
                let max = 0;
                for (const el of document.querySelectorAll('.card, .btn, .sidebar-shell, .sidebar-link, .theme-option, a, button')) {
                    const style = getComputedStyle(el);
                    for (const value of [...toSeconds(style.transitionDuration), ...toSeconds(style.animationDuration)]) {
                        if (!Number.isNaN(value)) max = Math.max(max, value);
                    }
                }
                return max;
            }
            """);

        Assert.True(slowest <= 0.001, $"{name}: a transition or animation runs {slowest * 1000:0.##}ms under reduced motion.");
    }

    [AppUnderTestTheory]
    [MemberData(nameof(Screens))]
    public async Task ForcedColors_KeepsControlBoundariesAndTheFocusRing(string name, string path)
    {
        var (context, page) = await browsers.NewPageAsync(ViewportScenario.Desktop);
        await using var _ = context;
        await page.EmulateMediaAsync(new PageEmulateMediaOptions { ForcedColors = ForcedColors.Active });
        await page.GotoAsync(E2EEnvironment.Url(path));
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var unbounded = await page.EvaluateAsync<string[]>("""
            () => [...document.querySelectorAll('.btn, .theme-option, .form-control, .form-select')]
                .filter(el => el.offsetParent !== null)
                .filter(el => {
                    const s = getComputedStyle(el);
                    return parseFloat(s.borderTopWidth) === 0 && s.outlineStyle === 'none';
                })
                .map(el => el.className)
            """);
        Assert.True(unbounded.Length == 0, $"{name}: controls without a border or outline in forced colors: {string.Join(" | ", unbounded)}");

        await page.Keyboard.PressAsync("Tab");
        await page.Locator(".sidebar-nav a.sidebar-link").First.FocusAsync();
        var ring = await page.EvaluateAsync<string>("() => { const s = getComputedStyle(document.activeElement); return s.outlineStyle + ' ' + s.outlineWidth; }");
        Assert.DoesNotContain("none", ring);
    }

    [AppUnderTestTheory]
    [MemberData(nameof(Screens))]
    public async Task Reflow_HasNoHorizontalOverflowAt320Pixels(string name, string path)
    {
        var (context, page) = await browsers.NewPageAsync(new ViewportScenario("reflow", 320, 640));
        await using var _ = context;
        await page.GotoAsync(E2EEnvironment.Url(path));
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        Assert.True(
            await page.EvaluateAsync<bool>("() => document.documentElement.scrollWidth <= document.documentElement.clientWidth"),
            $"{name}: the page scrolls horizontally at 320px.");
    }

    [AppUnderTestTheory]
    [MemberData(nameof(Screens))]
    public async Task TargetSize_PrimaryControlsAre44Pixels_AndOthersAtLeast24(string name, string path)
    {
        var (context, page) = await browsers.NewPageAsync(ViewportScenario.Phone);
        await using var _ = context;
        await page.GotoAsync(E2EEnvironment.Url(path));
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var small = await page.EvaluateAsync<string[]>("""
            () => {
                const primary = new Set(['sidebar-toggle']);
                return [...document.querySelectorAll('button, .btn, input:not(.btn-check), select, textarea, .sidebar-toggle')]
                    .filter(el => el.offsetParent !== null || getComputedStyle(el).position === 'fixed')
                    .map(el => {
                        const box = el.getBoundingClientRect();
                        const minimum = [...el.classList].some(c => primary.has(c)) ? 44 : 24;
                        return { label: el.className || el.tagName, size: Math.min(box.width, box.height), minimum, visible: box.width > 0 && box.height > 0 };
                    })
                    .filter(item => item.visible && item.size < item.minimum)
                    .map(item => `${item.label} ${Math.round(item.size)}px < ${item.minimum}px`);
            }
            """);

        Assert.True(small.Length == 0, $"{name}: {string.Join("; ", small)}");
    }

    [AppUnderTestFact]
    public async Task Keyboard_CanCollapseAndExpandTheNavigation_WithAVisibleFocusIndicatorAtEachStep()
    {
        var (context, page) = await browsers.NewPageAsync(ViewportScenario.Desktop);
        await using var _ = context;
        await page.GotoAsync(E2EEnvironment.Url("/about"));
        await page.Locator(".sidebar-responsive-ready").WaitForAsync(new() { State = WaitForSelectorState.Attached });

        var reached = false;
        for (var i = 0; i < 6 && !reached; i++)
        {
            await page.Keyboard.PressAsync("Tab");
            reached = await page.EvaluateAsync<bool>("() => document.activeElement?.classList.contains('sidebar-toggle') === true");
        }

        Assert.True(reached, "The navigation button was not reachable by Tab.");

        foreach (var (key, expectedLabel) in new[] { ("Enter", "Expand navigation"), ("Space", "Collapse navigation") })
        {
            var ring = await page.EvaluateAsync<string>("() => { const s = getComputedStyle(document.activeElement); return s.outlineStyle + ' ' + s.outlineWidth; }");
            Assert.DoesNotContain("none", ring);

            await page.Keyboard.PressAsync(key);
            await Assertions.Expect(page.Locator(".sidebar-toggle")).ToHaveAttributeAsync("aria-label", expectedLabel);
            Assert.True(
                await page.EvaluateAsync<bool>("() => document.activeElement?.classList.contains('sidebar-toggle') === true"),
                "Focus left the navigation button after activating it.");
        }
    }
}
