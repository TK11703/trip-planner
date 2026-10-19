using Microsoft.Playwright;
using TripPlanner.E2E.Tests.Infrastructure;
using Xunit;

namespace TripPlanner.E2E.Tests;

[Trait("Category", "E2E")]
[Collection(BrowserFixture.CollectionName)]
public sealed class SidebarChromeRegressionTests(BrowserFixture browsers)
{
    [AppUnderTestFact]
    public async Task DirectLoadsAndNewTabsKeepBreadcrumbsFirstAndUseNormalAncestorAnchors()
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
        Assert.Equal("entry-breadcrumb",
            await content.EvaluateAsync<string>("element => element.firstElementChild?.className"));
        await Assertions.Expect(content.GetByRole(AriaRole.Navigation, new() { Name = "Breadcrumb" }))
            .ToBeVisibleAsync();
        await Assertions.Expect(content.GetByRole(AriaRole.Navigation, new() { Name = "Breadcrumb" })
                .GetByText(currentPage, new() { Exact = true }))
            .ToBeVisibleAsync();
    }

    private static async Task AssertHomeBreadcrumbIsNormalAnchorAsync(IPage page)
    {
        var home = page.Locator("nav[aria-label='Breadcrumb'] a").First;
        Assert.Equal("A", await home.EvaluateAsync<string>("element => element.tagName"));
        Assert.Equal("/", await home.GetAttributeAsync("href"));
        Assert.Null(await home.GetAttributeAsync("onclick"));
    }
}
