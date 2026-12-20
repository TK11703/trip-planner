using Microsoft.Playwright;
using TripPlanner.E2E.Tests.Infrastructure;
using Xunit;

namespace TripPlanner.E2E.Tests;

/// <summary>Trailhead fonts load from the app's own origin, once, and the layout survives without them.</summary>
[Trait("Category", "E2E")]
[Collection(BrowserFixture.CollectionName)]
public sealed class FontLoadingTests(BrowserFixture browsers)
{
    private const string DisplayFont = "bricolage-grotesque-latin-wght-normal.woff2";

    public static TheoryData<string, string> Screens() => KeyScreens.PublicRoutes();

    [AppUnderTestTheory]
    [MemberData(nameof(Screens))]
    public async Task FontRequests_AreSameOrigin_AndTheDisplayFontIsFetchedOnce(string name, string path)
    {
        var (context, page) = await browsers.NewPageAsync(ViewportScenario.Desktop);
        await using var _ = context;
        var fontUrls = new List<string>();
        page.Request += (_, request) =>
        {
            if (request.ResourceType == "font" || request.Url.EndsWith(".woff2", StringComparison.OrdinalIgnoreCase))
            {
                fontUrls.Add(request.Url);
            }
        };

        await page.GotoAsync(E2EEnvironment.Url(path));
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var origin = new Uri(E2EEnvironment.BaseUrl!).GetLeftPart(UriPartial.Authority);
        Assert.All(fontUrls, url => Assert.StartsWith(origin, url, StringComparison.OrdinalIgnoreCase));
        Assert.True(
            fontUrls.Count(u => u.EndsWith(DisplayFont, StringComparison.OrdinalIgnoreCase)) == 1,
            $"{name}: expected one request for {DisplayFont}, saw: {string.Join(" | ", fontUrls)}");
    }

    [AppUnderTestTheory]
    [InlineData(360, 800)]
    [InlineData(768, 1024)]
    [InlineData(1280, 900)]
    public async Task WithFontsBlocked_ThePageStillHasNoHorizontalOverflow(int width, int height)
    {
        var (context, page) = await browsers.NewPageAsync(new ViewportScenario($"fonts-blocked-{width}", width, height));
        await using var _ = context;
        await page.RouteAsync("**/*.woff2", route => route.AbortAsync());

        foreach (var screen in KeyScreens.Public)
        {
            await page.GotoAsync(E2EEnvironment.Url(screen.Path));
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

            Assert.True(
                await page.EvaluateAsync<bool>("() => document.documentElement.scrollWidth <= document.documentElement.clientWidth"),
                $"{screen.Name}: the page scrolls horizontally at {width}px with fonts blocked.");
        }
    }
}
