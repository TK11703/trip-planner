using System.Text.RegularExpressions;
using Microsoft.Playwright;
using TripPlanner.E2E.Tests.Infrastructure;
using Xunit;

namespace TripPlanner.E2E.Tests;

/// <summary>
/// Feature 042: confirmation notices and the unsaved-changes guard. These need a signed-in storage state and a seeded
/// trip with at least one item (see <see cref="E2EEnvironment.SignedInSkipReason"/>); without them they skip.
/// </summary>
[Trait("Category", "E2E")]
[Collection(BrowserFixture.CollectionName)]
public sealed class FeedbackFlowTests(BrowserFixture browsers)
{
    private const string Notice = "[data-testid='feedback-notice']";
    private const string Guard = "dialog[data-testid='unsaved-changes-confirm']";

    private async Task<(IBrowserContext Context, IPage Page, string EditPath)> OpenItemFormAsync(ViewportScenario viewport, string theme = "light")
    {
        var (context, page) = await browsers.NewSignedInPageAsync(viewport);
        await context.AddCookiesAsync([new Cookie { Name = "tp-theme", Value = theme, Url = E2EEnvironment.BaseUrl! }]);
        await page.EmulateMediaAsync(new PageEmulateMediaOptions { ColorScheme = theme == "dark" ? ColorScheme.Dark : ColorScheme.Light });
        await page.GotoAsync(E2EEnvironment.Url($"/trips/{E2EEnvironment.TripId:D}?view=table&tab=details"));
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // The href is the full-page route, so this exercises the same flow at every width.
        var href = await page.Locator("a[data-tp-edit^='item:']:not([data-tp-edit='item:new'])").First.GetAttributeAsync("href");
        await page.GotoAsync(E2EEnvironment.Url(href!));
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await Assertions.Expect(page.GetByRole(AriaRole.Button, new() { Name = "Save" })).ToBeVisibleAsync();
        // The interactive circuit must be up before the form is edited, or the unsaved-changes guard is not armed yet.
        await page.Locator(".sidebar-responsive-ready").WaitForAsync(new() { State = WaitForSelectorState.Attached });
        await page.WaitForTimeoutAsync(500);
        return (context, page, href!);
    }

    [SignedInAppUnderTestFact]
    public async Task SavingAnItem_ShowsAnAnnouncedNoticeOnTheTripPage_ThatClearsAfterFiveSeconds()
    {
        var (context, page, _) = await OpenItemFormAsync(ViewportScenario.Desktop);
        await using var _ = context;

        await page.GetByRole(AriaRole.Button, new() { Name = "Save" }).ClickAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new Regex($"/trips/{E2EEnvironment.TripId:D}(\\?|$)"));
        var notice = page.Locator(Notice).First;
        await Assertions.Expect(notice).ToContainTextAsync("Item saved");
        Assert.Equal("status", await notice.GetAttributeAsync("role"));
        // A notice under the pointer is paused on purpose, so move away before timing it.
        await page.Mouse.MoveAsync(900, 150);
        await Assertions.Expect(notice).ToBeHiddenAsync(new() { Timeout = 9_000 });
    }

    [SignedInAppUnderTestFact]
    public async Task UnsavedGuard_TrapsFocus_ClosesOnEscape_AndReturnsFocusToTheLink()
    {
        var (context, page, _) = await OpenItemFormAsync(ViewportScenario.Desktop);
        await using var _ = context;
        var title = page.Locator("#item-name");
        var edited = $"{await title.InputValueAsync()} edited";
        await title.FillAsync(edited);

        var tripsCrumb = page.Locator("nav[aria-label='Breadcrumb'] a[href='/trips']");
        await tripsCrumb.ClickAsync();
        var guard = page.Locator(Guard);
        await Assertions.Expect(guard).ToBeVisibleAsync();

        for (var i = 0; i < 6; i++)
        {
            await page.Keyboard.PressAsync("Tab");
            // The modal makes the page inert, so Tab either stays in the dialog or leaves to the browser (body).
            Assert.True(await page.EvaluateAsync<bool>("() => document.activeElement === document.body || !!document.activeElement?.closest(\"dialog[data-testid='unsaved-changes-confirm']\")"),
                $"Focus reached page content outside the dialog after {i + 1} Tab presses.");
        }

        await page.Keyboard.PressAsync("Escape");

        await Assertions.Expect(guard).ToBeHiddenAsync();
        Assert.Contains("/edit", page.Url, StringComparison.Ordinal);
        Assert.Equal(edited, await title.InputValueAsync());
        await Assertions.Expect(tripsCrumb).ToBeFocusedAsync();
    }

    [SignedInAppUnderTestTheory]
    [InlineData("light", 1280)]
    [InlineData("dark", 1280)]
    [InlineData("light", 360)]
    [InlineData("dark", 360)]
    public async Task NoticeAndGuardDialog_HaveNoSeriousOrCriticalViolations(string theme, int width)
    {
        var (context, page, _) = await OpenItemFormAsync(new ViewportScenario("scan", width, 900), theme);
        await using var _ = context;
        var title = page.Locator("#item-name");
        await title.FillAsync($"{await title.InputValueAsync()} edited");
        // The breadcrumb is hidden on a phone, so leave through the heading's back link there.
        await (width < 768 ? page.Locator("header.entry-page-heading .entry-page-back") : page.Locator("nav[aria-label='Breadcrumb'] a[href='/trips']")).ClickAsync();
        await Assertions.Expect(page.Locator(Guard)).ToBeVisibleAsync();

        var withDialog = await AccessibilityScanner.ScanPageAsync(page, $"Guard dialog [{theme}, {width}px]");
        Assert.True(withDialog.Count == 0, string.Join(Environment.NewLine, withDialog));

        await page.Locator("#unsaved-changes-discard").ClickAsync();
        // Desktop leaves for the Trips list; a phone's back link leaves for the trip page.
        await Assertions.Expect(page).Not.ToHaveURLAsync(new Regex("/edit"));
        var (saved, savedPage, _) = await OpenItemFormAsync(new ViewportScenario("scan", width, 900), theme);
        await using var _2 = saved;
        await savedPage.GetByRole(AriaRole.Button, new() { Name = "Save" }).ClickAsync();
        await Assertions.Expect(savedPage.Locator(Notice).First).ToBeVisibleAsync();

        var withNotice = await AccessibilityScanner.ScanPageAsync(savedPage, $"Notice [{theme}, {width}px]");
        Assert.True(withNotice.Count == 0, string.Join(Environment.NewLine, withNotice));
    }
}
