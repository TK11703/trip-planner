using Microsoft.Playwright;
using TripPlanner.E2E.Tests.Infrastructure;
using Xunit;

namespace TripPlanner.E2E.Tests;

/// <summary>System mode follows the device appearance, live, with no stored choice.</summary>
[Trait("Category", "E2E")]
[Collection(BrowserFixture.CollectionName)]
public sealed class ThemeSystemModeFlowTests(BrowserFixture browsers)
{
    private static Task<string> ResolvedAsync(IPage page) =>
        page.EvaluateAsync<string>("() => document.documentElement.dataset.bsTheme");

    private static Task<string> ChosenAsync(IPage page) =>
        page.EvaluateAsync<string>("() => document.documentElement.dataset.themeMode");

    private static Task<string> PageColorAsync(IPage page) =>
        page.EvaluateAsync<string>("""
            () => {
                const probe = document.createElement('span');
                probe.style.color = 'var(--tp-page)';
                document.body.append(probe);
                const color = getComputedStyle(probe).color;
                probe.remove();
                return color;
            }
            """);

    [AppUnderTestTheory]
    [InlineData(EmulatedColorScheme.Light, "light")]
    [InlineData(EmulatedColorScheme.Dark, "dark")]
    public async Task FirstVisit_FollowsTheDeviceAppearance_WithNoStoredChoice(EmulatedColorScheme device, string expected)
    {
        var (context, page) = await browsers.NewPageAsync(ViewportScenario.Desktop);
        await using var _ = context;
        await page.EmulateMediaAsync(new PageEmulateMediaOptions { ColorScheme = device == EmulatedColorScheme.Dark ? ColorScheme.Dark : ColorScheme.Light });

        await page.GotoAsync(E2EEnvironment.Url("/about"));

        Assert.Equal("system", await ChosenAsync(page));
        Assert.Equal(expected, await ResolvedAsync(page));
        Assert.DoesNotContain(await context.CookiesAsync(), c => c.Name == "tp-theme");
    }

    [AppUnderTestFact]
    public async Task SwitchingTheDevice_WhileOpen_ChangesTheAppearanceWithoutReload()
    {
        var (context, page) = await browsers.NewPageAsync(ViewportScenario.Desktop);
        await using var _ = context;
        await page.EmulateMediaAsync(new PageEmulateMediaOptions { ColorScheme = ColorScheme.Light });
        await page.GotoAsync(E2EEnvironment.Url("/about"));
        var lightPage = await PageColorAsync(page);
        Assert.Equal("light", await ResolvedAsync(page));

        await page.EmulateMediaAsync(new PageEmulateMediaOptions { ColorScheme = ColorScheme.Dark });
        await page.WaitForFunctionAsync("() => document.documentElement.dataset.bsTheme === 'dark'");

        Assert.NotEqual(lightPage, await PageColorAsync(page));
        Assert.Equal("system", await ChosenAsync(page));
    }

    [AppUnderTestFact]
    public async Task ManualChoice_OverridesTheDevice_AndSurvivesReload()
    {
        var (context, page) = await browsers.NewPageAsync(ViewportScenario.Desktop);
        await using var _ = context;
        await page.EmulateMediaAsync(new PageEmulateMediaOptions { ColorScheme = ColorScheme.Dark });
        await page.GotoAsync(E2EEnvironment.Url("/about"));

        await page.EvaluateAsync("() => window.tripPlannerTheme.applyTheme('light', 'temporaryVisitorChoice', true)");
        await page.ReloadAsync();

        Assert.Equal("light", await ChosenAsync(page));
        Assert.Equal("light", await ResolvedAsync(page));
        Assert.Contains(await context.CookiesAsync(), c => c.Name == "tp-theme" && c.Value == "light");
    }
}
