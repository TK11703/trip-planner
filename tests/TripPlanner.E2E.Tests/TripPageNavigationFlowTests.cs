using System.Text.RegularExpressions;
using Microsoft.Playwright;
using TripPlanner.E2E.Tests.Infrastructure;
using Xunit;

namespace TripPlanner.E2E.Tests;

/// <summary>
/// Feature 045: labeled trip header menus, a visible Trips scope switch with the <c>/shared</c> redirect, a regrouped
/// sidebar, and in-place assignment of unassigned items. These need a signed-in storage state and a seeded trip (see
/// <see cref="E2EEnvironment.SignedInSkipReason"/>); without them they skip.
/// </summary>
[Trait("Category", "E2E")]
[Collection(BrowserFixture.CollectionName)]
public sealed class TripPageNavigationFlowTests(BrowserFixture browsers)
{
    private static readonly ViewportScenario Wide = new("wide", 1280, 900);
    private static readonly ViewportScenario Smallest = new("smallest", 320, 700);

    private async Task<(IBrowserContext Context, IPage Page)> OpenAsync(ViewportScenario viewport, string path, string theme = "light")
    {
        var (context, page) = await browsers.NewSignedInPageAsync(viewport);
        await context.AddCookiesAsync([new Cookie { Name = "tp-theme", Value = theme, Url = E2EEnvironment.BaseUrl! }]);
        await page.EmulateMediaAsync(new PageEmulateMediaOptions { ColorScheme = theme == "dark" ? ColorScheme.Dark : ColorScheme.Light });
        await page.GotoAsync(E2EEnvironment.Url(path));
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        return (context, page);
    }

    private static string TripPath(string query = "") => $"/trips/{E2EEnvironment.TripId:D}?tab=overview{query}";

    [SignedInAppUnderTestFact]
    public async Task HeaderMenus_OpenAndCloseByKeyboard_AndAddLegOpensThePanel()
    {
        var (context, page) = await OpenAsync(Wide, TripPath());
        await using var _ = context;

        var toggle = page.Locator("[data-testid='trip-add-menu'] > button");
        await toggle.FocusAsync();
        await page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(page.Locator("[data-testid='trip-add-menu'] .dropdown-menu")).ToBeVisibleAsync();
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(page.Locator("[data-testid='trip-add-menu'] .dropdown-menu")).ToBeHiddenAsync();

        await toggle.ClickAsync();
        await page.Locator("[data-testid='trip-add-menu'] a[data-tp-edit='leg:new']").ClickAsync();

        await Assertions.Expect(page.Locator("dialog[data-testid='trip-editor-panel']")).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator("[data-testid='trip-add-menu'] .dropdown-menu")).ToBeHiddenAsync();
    }

    [SignedInAppUnderTestFact]
    public async Task MoreMenu_DeleteAsksFirst()
    {
        var (context, page) = await OpenAsync(Wide, TripPath());
        await using var _ = context;

        await page.Locator("[data-testid='trip-more-menu'] > button").ClickAsync();
        await page.Locator("[data-testid='trip-more-menu'] .dropdown-item.text-danger").ClickAsync();

        await Assertions.Expect(page.Locator(".modal-title")).ToHaveTextAsync("Delete trip");
        await page.Locator(".modal-footer .btn-outline-secondary, .modal-footer .btn-secondary").First.ClickAsync();
        await Assertions.Expect(page).ToHaveURLAsync(new Regex($"/trips/{E2EEnvironment.TripId:D}"));
    }

    [SignedInAppUnderTestFact]
    public async Task OnTheSmallestPhone_TheHeaderWrapsWithoutOverflow_AndEveryControlIsAtLeast44High()
    {
        var (context, page) = await OpenAsync(Smallest, TripPath());
        await using var _ = context;

        var overflows = await page.EvaluateAsync<bool>("() => document.documentElement.scrollWidth > document.documentElement.clientWidth");
        var shortest = await page.EvaluateAsync<double>("() => Math.min(...[...document.querySelectorAll('.trip-header-actions > .btn, .trip-header-actions > .dropdown > .btn')].map(b => b.getBoundingClientRect().height))");

        Assert.False(overflows, "The trip page scrolls sideways at 320px.");
        Assert.True(shortest >= 44, $"A header control is {shortest}px high.");
    }

    [SignedInAppUnderTestFact]
    public async Task ScopeSwitch_KeepsFilters_AndTheOldSharedAddressRedirects()
    {
        var (context, page) = await OpenAsync(Wide, "/trips?q=trip");
        await using var _ = context;

        await page.GetByRole(AriaRole.Link, new() { Name = "Shared with me" }).ClickAsync();
        await Assertions.Expect(page).ToHaveURLAsync(new Regex(@"q=trip.*scope=shared|scope=shared.*q=trip"));
        await Assertions.Expect(page.Locator("[data-testid='trip-scope-switch'] [aria-current='page']")).ToHaveTextAsync("Shared with me");

        await page.GotoAsync(E2EEnvironment.Url("/shared?page=1&pageSize=12"));
        await Assertions.Expect(page).ToHaveURLAsync(new Regex(@"/trips\?.*scope=shared"));
    }

    [SignedInAppUnderTestFact]
    public async Task Sidebar_HasPlanReviewHelpAndAccountGroups_AndNoSharedItem()
    {
        var (context, page) = await OpenAsync(Wide, "/trips?scope=shared");
        await using var _ = context;

        var titles = await page.Locator(".sidebar-group-title").AllTextContentsAsync();

        Assert.Equal(["Plan", "Review", "Help", "Account"], titles);
        Assert.Equal(0, await page.Locator(".sidebar-nav a[href='/shared']").CountAsync());
        await Assertions.Expect(page.Locator(".sidebar-nav a[href='/trips']")).ToHaveAttributeAsync("aria-current", "page");
    }

    [SignedInAppUnderTestTheory]
    [InlineData("light", 1280)]
    [InlineData("dark", 1280)]
    [InlineData("light", 360)]
    [InlineData("dark", 360)]
    public async Task TripPageAndTripsPage_HaveNoSeriousOrCriticalViolations(string theme, int width)
    {
        foreach (var path in new[] { TripPath(), "/trips" })
        {
            var (context, page) = await OpenAsync(new ViewportScenario("scan", width, 900), path, theme);
            await using var _ = context;

            var violations = await AccessibilityScanner.ScanPageAsync(page, $"{path} [{theme}, {width}px]");

            Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
        }
    }
}
