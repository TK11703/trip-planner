using System.Text.RegularExpressions;
using Microsoft.Playwright;
using TripPlanner.E2E.Tests.Infrastructure;
using Xunit;

namespace TripPlanner.E2E.Tests;

/// <summary>
/// Feature 043: legs and items open in a side panel on the trip page. These need a signed-in storage state and a
/// seeded trip (see <see cref="E2EEnvironment.SignedInSkipReason"/>); without them they skip.
/// </summary>
[Trait("Category", "E2E")]
[Collection(BrowserFixture.CollectionName)]
public sealed partial class InPlaceEditFlowTests(BrowserFixture browsers)
{
    private const string Panel = "dialog[data-testid='trip-editor-panel']";
    private const string ItemLink = "a[data-tp-edit^='item:']:not([data-tp-edit='item:new'])";

    private static readonly ViewportScenario Wide = new("wide", 1280, 900);

    private static string TripUrl(string query = "") =>
        E2EEnvironment.Url($"/trips/{E2EEnvironment.TripId:D}?view=table&tab=details{query}");

    private async Task<(IBrowserContext Context, IPage Page)> OpenTripAsync(ViewportScenario viewport, string query = "")
    {
        var (context, page) = await browsers.NewSignedInPageAsync(viewport);
        await page.GotoAsync(TripUrl(query));
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        return (context, page);
    }

    [SignedInAppUnderTestFact]
    public async Task SelectingAnItem_OpensThePanelBesideTheItinerary_AndBackClosesIt()
    {
        var (context, page) = await OpenTripAsync(Wide);
        await using var _ = context;

        await page.Locator(ItemLink).First.ClickAsync();

        await Assertions.Expect(page.Locator(Panel)).ToBeVisibleAsync();
        await Assertions.Expect(page).ToHaveURLAsync(EditUrl());
        await Assertions.Expect(page.Locator(".tp-itinerary-table-region")).ToBeVisibleAsync();
        Assert.Equal("H2", await page.EvaluateAsync<string>("() => document.activeElement?.tagName"));

        await page.GoBackAsync();

        await Assertions.Expect(page.Locator(Panel)).ToBeHiddenAsync();
        await Assertions.Expect(page).Not.ToHaveURLAsync(EditUrl());
    }

    [SignedInAppUnderTestFact]
    public async Task APanelLink_OpensTheSamePanelWhenLoadedDirectly()
    {
        var (context, page) = await OpenTripAsync(Wide);
        await using var _ = context;
        var edit = await page.Locator(ItemLink).First.GetAttributeAsync("data-tp-edit");

        await page.GotoAsync(TripUrl($"&edit={edit}"));

        await Assertions.Expect(page.Locator(Panel)).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator($"{Panel} h2")).ToHaveTextAsync("Edit item");
    }

    [SignedInAppUnderTestFact]
    public async Task ModifiedClick_OpensTheFullPageInANewTab()
    {
        var (context, page) = await OpenTripAsync(Wide);
        await using var _ = context;

        var popup = await context.RunAndWaitForPageAsync(() =>
            page.Locator(ItemLink).First.ClickAsync(new() { Modifiers = [KeyboardModifier.Control] }));

        await popup.WaitForLoadStateAsync();
        Assert.Matches(ItemEditPath(), popup.Url);
        Assert.Equal(0, await page.Locator(Panel).CountAsync());
    }

    [SignedInAppUnderTestFact]
    public async Task OnAPhone_SelectingAnItemOpensTheFullEntryPage()
    {
        var (context, page) = await OpenTripAsync(ViewportScenario.Phone);
        await using var _ = context;

        await page.Locator(ItemLink).First.ClickAsync();

        await Assertions.Expect(page).ToHaveURLAsync(ItemEditPath());
        Assert.Equal(0, await page.Locator(Panel).CountAsync());
    }

    [SignedInAppUnderTestFact]
    public async Task Keyboard_OpensTheEditor_TrapsFocus_AndEscapeReturnsToTheOpener()
    {
        var (context, page) = await OpenTripAsync(Wide);
        await using var _ = context;
        var opener = page.Locator(ItemLink).First;
        var openerId = await opener.GetAttributeAsync("id");

        await opener.FocusAsync();
        await page.Keyboard.PressAsync("Enter");

        await Assertions.Expect(page.Locator(Panel)).ToBeVisibleAsync();
        Assert.Equal("H2", await page.EvaluateAsync<string>("() => document.activeElement?.tagName"));
        for (var press = 0; press < 14; press++)
        {
            await page.Keyboard.PressAsync("Tab");
            Assert.True(await page.EvaluateAsync<bool>("() => !!document.activeElement?.closest('dialog')"), $"Focus left the panel on Tab {press + 1}.");
        }

        await page.Keyboard.PressAsync("Escape");

        await Assertions.Expect(page.Locator(Panel)).ToBeHiddenAsync();
        Assert.Equal(openerId, await page.EvaluateAsync<string>("() => document.activeElement?.id"));
    }

    [SignedInAppUnderTestFact]
    public async Task ClosingADirtyPanel_AsksBeforeDiscarding()
    {
        var (context, page) = await OpenTripAsync(Wide);
        await using var _ = context;
        await page.Locator(ItemLink).First.ClickAsync();
        await Assertions.Expect(page.Locator(Panel)).ToBeVisibleAsync();

        await page.Locator("#item-name").PressSequentiallyAsync(" edited");
        await page.Keyboard.PressAsync("Escape");

        await Assertions.Expect(page.Locator("dialog[data-testid='unsaved-changes-confirm']")).ToBeVisibleAsync();
        await page.Locator("#unsaved-changes-keep").ClickAsync();
        await Assertions.Expect(page.Locator(Panel)).ToBeVisibleAsync();
        await page.Locator(".tp-editor-header .btn-close").ClickAsync();
        await page.Locator("#unsaved-changes-discard").ClickAsync();
        await Assertions.Expect(page.Locator(Panel)).ToBeHiddenAsync();
    }

    [SignedInAppUnderTestFact]
    public async Task SavingFromTheTimeline_KeepsTheTabViewAndDate()
    {
        var (context, page) = await browsers.NewSignedInPageAsync(Wide);
        await using var _ = context;
        await page.GotoAsync(E2EEnvironment.Url($"/trips/{E2EEnvironment.TripId:D}?view=timeline&tab=details"));
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await page.GetByRole(AriaRole.Button, new() { Name = "Go to next day" }).ClickAsync();
        await page.WaitForURLAsync(new Regex("date="));
        var open = System.Web.HttpUtility.ParseQueryString(new Uri(page.Url).Query);
        // A native click avoids Playwright scrolling a long item into view, which would move the active day.
        await page.Locator("a.ttl-item[data-tp-edit]").First.EvaluateAsync("element => element.click()");
        await Assertions.Expect(page.Locator(Panel)).ToBeVisibleAsync();

        await page.GetByRole(AriaRole.Button, new() { Name = "Save" }).ClickAsync();

        await Assertions.Expect(page.Locator(Panel)).ToBeHiddenAsync();
        await Assertions.Expect(page.Locator("[data-testid='feedback-notice']")).ToContainTextAsync("Item saved");
        var saved = System.Web.HttpUtility.ParseQueryString(new Uri(page.Url).Query);
        Assert.Equal(open["view"], saved["view"]);
        Assert.Equal(open["date"], saved["date"]);
        Assert.Equal("details", saved["tab"]);
        Assert.Null(saved["edit"]);
    }

    [SignedInAppUnderTestTheory]
    [InlineData("light")]
    [InlineData("dark")]
    public async Task OpenPanel_HasNoSeriousOrCriticalViolations(string theme)
    {
        var (context, page) = await browsers.NewSignedInPageAsync(Wide);
        await using var _ = context;
        await context.AddCookiesAsync([new Cookie { Name = "tp-theme", Value = theme, Url = E2EEnvironment.BaseUrl! }]);
        await page.EmulateMediaAsync(new PageEmulateMediaOptions { ColorScheme = theme == "dark" ? ColorScheme.Dark : ColorScheme.Light });
        await page.GotoAsync(TripUrl());
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await page.Locator(ItemLink).First.ClickAsync();
        await Assertions.Expect(page.Locator(Panel)).ToBeVisibleAsync();

        var violations = await AccessibilityScanner.ScanPageAsync(page, $"Editor panel [{theme}]");

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    private static Regex EditUrl() => new(@"[?&]edit=item:[0-9a-f-]{36}", RegexOptions.IgnoreCase);

    private static Regex ItemEditPath() => ItemEditPathPattern();

    [GeneratedRegex(@"/trips/[0-9a-f-]{36}/items/[0-9a-f-]{36}/edit", RegexOptions.IgnoreCase)]
    private static partial Regex ItemEditPathPattern();
}
