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
                const primary = new Set(['sidebar-toggle', 'topbar-sign-in']);
                return [...document.querySelectorAll('button, .btn, input:not(.btn-check), select, textarea, .sidebar-toggle, .topbar-sign-in, .theme-option')]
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
    public async Task Keyboard_CanChangeTheTheme_WithAVisibleFocusIndicatorAtEachStep()
    {
        var (context, page) = await browsers.NewPageAsync(ViewportScenario.Desktop);
        await using var _ = context;
        await page.GotoAsync(E2EEnvironment.Url("/about"));
        await page.Locator(".sidebar-responsive-ready").WaitForAsync(new() { State = WaitForSelectorState.Attached });

        await page.Keyboard.PressAsync("Tab"); // establishes keyboard modality so :focus-visible applies
        await page.Locator("input[name='theme-mode']").First.FocusAsync();

        var changed = false;
        for (var step = 0; step < 4 && !changed; step++)
        {
            await page.Keyboard.PressAsync("ArrowRight");
            await page.WaitForTimeoutAsync(100);
            var focus = await page.EvaluateAsync<string>("""
                () => {
                    const ring = document.querySelector('.btn-check:focus-visible + .btn');
                    if (!ring) return 'missing';
                    const s = getComputedStyle(ring);
                    return s.outlineStyle !== 'none' || s.boxShadow !== 'none' ? 'visible' : 'hidden';
                }
                """);
            Assert.Equal("visible", focus);

            var mode = await page.EvaluateAsync<string>("() => document.documentElement.dataset.themeMode");
            changed = mode is "light" or "dark";
        }

        Assert.True(changed, "Arrow keys never selected a Light or Dark theme.");
    }
}
