using System.Text.RegularExpressions;
using Microsoft.Playwright;
using TripPlanner.E2E.Tests.Infrastructure;
using Xunit;

namespace TripPlanner.E2E.Tests;

/// <summary>
/// Feature 049: the trip page sections and the Trips list on the signed-in fixture trip. These need a signed-in
/// storage state and a seeded trip (see <see cref="E2EEnvironment.SignedInSkipReason"/>); without them they skip.
/// Cases that need data the fixture lacks use <see cref="TripSurfaceTestData"/> and skip with a reason when it cannot be created.
/// </summary>
[Trait("Category", "E2E")]
[Collection(BrowserFixture.CollectionName)]
public sealed class TripSurfacesFlowTests(BrowserFixture browsers)
{
    private async Task<(IBrowserContext Context, IPage Page)> OpenAsync(int width, int height, string path, string theme = "light")
    {
        var (context, page) = await browsers.NewSignedInPageAsync(new ViewportScenario("flow", width, height));
        await TripSurfaceProbes.SetThemeAsync(context, page, theme);
        await page.GotoAsync(E2EEnvironment.Url(path));
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        return (context, page);
    }

    private static string TripPath(string query) => $"/trips/{E2EEnvironment.TripId:D}?{query}";

    [SignedInAppUnderTestFact]
    public async Task TripPage_ShowsTheSectionTabs()
    {
        var (context, page) = await OpenAsync(1280, 900, TripPath("tab=overview"));
        await using var _ = context;

        var tabs = page.GetByRole(AriaRole.Navigation, new() { Name = "Trip sections" }).GetByRole(AriaRole.Link);
        await Assertions.Expect(tabs).ToHaveCountAsync(3);
    }

    // ===== Trips list (US6, FR-036) =====

    private static async Task ApplySearchAsync(IPage page, string term)
    {
        await page.Locator("#trip-search").FillAsync(term);
        await page.Locator("#trip-search").PressAsync("Enter");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    [SignedInAppUnderTestTheory]
    [InlineData(320, false, false)]
    [InlineData(320, true, false)]
    [InlineData(320, false, true)]
    [InlineData(320, true, true)]
    public async Task TripsList_DoesNotScrollSideways_AtPhoneWidthAndRaisedText(int width, bool largeText, bool shared)
    {
        var (context, page) = await OpenAsync(width, 800, "/trips");
        await using var _ = context;
        if (largeText)
        {
            await TripSurfaceProbes.ScaleTextAsync(page);
        }

        if (shared)
        {
            await page.GetByRole(AriaRole.Link, new() { Name = "Shared with me" }).ClickAsync();
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        }

        var filled = await TripSurfaceProbes.MeasureOverflowAsync(page);
        Assert.False(filled.Overflows, $"Trips list (shared={shared}, largeText={largeText}): {filled}");

        // A filter with no match and an unbroken long search term (the empty and filtered state).
        await ApplySearchAsync(page, new string('Q', 100));
        var empty = await TripSurfaceProbes.MeasureOverflowAsync(page);
        Assert.False(empty.Overflows, $"Trips list empty state (shared={shared}, largeText={largeText}): {empty}");
    }

    [SignedInAppUnderTestTheory]
    [InlineData(320)]
    [InlineData(360)]
    [InlineData(768)]
    [InlineData(1280)]
    public async Task TripsList_ScopeLinks_AreTouchSized_AndTheCurrentOneIsMarkedAndFilled(int width)
    {
        var (context, page) = await OpenAsync(width, 800, "/trips");
        await using var _ = context;

        var links = await TripSurfaceProbes.MeasureTargetsAsync(page, "[data-testid='trip-scope-switch'] a");
        Assert.Equal(2, links.Count);
        Assert.All(links, link => Assert.True(link.Height >= 44, $"{link.Description} is {link.Height}px tall."));

        var current = page.Locator("[data-testid='trip-scope-switch'] [aria-current='page']");
        await Assertions.Expect(current).ToHaveCountAsync(1);
        await Assertions.Expect(current).ToHaveClassAsync(new Regex(@"\bbtn-primary\b"));

        var overflow = await TripSurfaceProbes.MeasureOverflowAsync(page);
        Assert.False(overflow.Overflows, overflow.ToString());
        if (width >= 768)
        {
            await Assertions.Expect(page.Locator(".trip-card").First).ToBeVisibleAsync();
            await Assertions.Expect(page.GetByRole(AriaRole.Navigation, new() { Name = "Trips pages" })).ToBeVisibleAsync();
        }
    }

    [SignedInDataFact]
    public async Task TripsList_KeepsALongNameAndManyBadgesInsideTheCard()
    {
        var token = $"Zq{Guid.NewGuid():N}"[..10];
        var name = $"{token} {new string('W', 70)} {new string('m', 70)}";
        await using var trip = await TripSurfaceTestData.CreateTripAsync(browsers, name, new string('d', 80));

        foreach (var largeText in new[] { false, true })
        {
            var (context, page) = await OpenAsync(320, 800, "/trips");
            await using var _ = context;
            if (largeText)
            {
                await TripSurfaceProbes.ScaleTextAsync(page);
            }

            await ApplySearchAsync(page, token);
            var card = page.Locator(".trip-card", new() { HasText = token }).First;
            await Assertions.Expect(card).ToBeVisibleAsync();

            var inside = await card.EvaluateAsync<bool>("""
                el => { const c = el.getBoundingClientRect(); return [...el.querySelectorAll('.badge, .trip-card-name, svg')].every(e => { const b = e.getBoundingClientRect(); return b.right <= c.right + 1 && b.left >= c.left - 1; }); }
                """);
            Assert.True(inside, $"Card content reaches outside the card (largeText={largeText}).");
            var overflow = await TripSurfaceProbes.MeasureOverflowAsync(page);
            Assert.False(overflow.Overflows, $"largeText={largeText}: {overflow}");
        }
    }

    // ===== Itinerary table (US3) =====

    private const string TableRegion = ".tp-itinerary-table-region";
    private static readonly string[] TableColumns = ["Title", "Location", "Start", "End", "Confirmation", "Cost"];

    [SignedInAppUnderTestTheory]
    [InlineData(768)]
    [InlineData(1100)]
    [InlineData(1280)]
    public async Task Table_FitsItsRegionWithoutAnInnerScroll_WithSixColumnsInOrder(int width)
    {
        var (context, page) = await OpenAsync(width, 900, TripPath("view=table&tab=details"));
        await using var _ = context;

        Assert.Equal(TableColumns, (await page.Locator($"{TableRegion} thead th").AllTextContentsAsync()).Take(6).ToArray());
        var regions = await page.Locator(TableRegion).EvaluateAllAsync<double[][]>("els => els.map(e => [e.clientWidth, e.scrollWidth])");
        Assert.NotEmpty(regions);
        Assert.All(regions, region => Assert.True(region[1] <= region[0] + 1, $"The table scrolls inside its region at {width}px ({region[1]} > {region[0]})."));

        var overflow = await TripSurfaceProbes.MeasureOverflowAsync(page);
        Assert.False(overflow.Overflows, overflow.ToString());
        if (width == 1280)
        {
            var cost = page.Locator($"{TableRegion} thead th", new() { HasTextString = "Cost" }).First;
            var box = await cost.BoundingBoxAsync();
            Assert.NotNull(box);
            Assert.True(box!.X + box.Width <= width, "The Cost column is cut off at 1280px.");
        }
    }

    [SignedInAppUnderTestFact]
    public async Task Table_At992pxWithTheExpandedSidebar_NeverScrollsTheWholePageSideways()
    {
        // The region is 643px wide here and may scroll about 45px inside its own named, focusable region (FR-016).
        var (context, page) = await OpenAsync(992, 900, TripPath("view=table&tab=details"));
        await using var _ = context;

        var overflow = await TripSurfaceProbes.MeasureOverflowAsync(page);
        Assert.False(overflow.Overflows, overflow.ToString());
        Assert.Equal("Itinerary table", await page.Locator(TableRegion).First.GetAttributeAsync("aria-label"));
    }

    [SignedInAppUnderTestTheory]
    [InlineData(360, false)]
    [InlineData(320, false)]
    [InlineData(320, true)]
    public async Task StackedTable_ExposesOneTablePerLeg_WithSixHeadersAndSixCellsPerRow_AndTouchSizedActions(int width, bool largeText)
    {
        var (context, page) = await OpenAsync(width, 900, TripPath("view=table&tab=details"));
        await using var _ = context;
        if (largeText)
        {
            await TripSurfaceProbes.ScaleTextAsync(page);
        }

        var tables = await page.Locator($"{TableRegion} table").CountAsync();
        Assert.True(tables > 0);
        Assert.Equal(tables, await page.GetByRole(AriaRole.Table).CountAsync());
        Assert.Equal(tables * 6, await page.Locator(TableRegion).GetByRole(AriaRole.Columnheader).CountAsync());

        var rows = page.Locator($"{TableRegion} tbody tr.tp-itinerary-item");
        var rowCount = await rows.CountAsync();
        Assert.True(rowCount > 0);
        for (var row = 0; row < rowCount; row++)
        {
            Assert.Equal(6, await rows.Nth(row).GetByRole(AriaRole.Cell).CountAsync());
        }

        var minimum = await TripSurfaceProbes.TargetMinPxAsync(page);
        var targets = await TripSurfaceProbes.MeasureTargetsAsync(page,
            $"{TableRegion} .tp-itinerary-title-action, {TableRegion} .tp-itinerary-row-add, {TableRegion} .tp-itinerary-leg-toggle, {TableRegion} .tp-itinerary-assign .btn, {TableRegion} .tp-itinerary-assign .form-select");
        Assert.NotEmpty(targets);
        Assert.All(targets, target => Assert.True(target.Height >= minimum - 0.5, $"{target.Description} is {target.Height}px tall (minimum {minimum}px)."));

        var overflow = await TripSurfaceProbes.MeasureOverflowAsync(page);
        Assert.False(overflow.Overflows, $"largeText={largeText}: {overflow}");
    }

    [SignedInDataFact]
    public async Task StackedTable_OnALongLeg_KeepsEverySixCellsAndEmptyColumnsInOrder()
    {
        await using var trip = await TripSurfaceTestData.CreateTripAsync(
            browsers, $"E2E 049 busy {Guid.NewGuid():N}"[..24], "Throwaway trip for the trip surface checks (safe to delete)",
            new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 3));
        await trip.SeedBusyLegAsync(new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 3), itemCount: 40);
        await trip.AddUnassignedItemAsync(new DateOnly(2027, 3, 2));

        var (context, page) = await OpenAsync(360, 900, $"/trips/{trip.TripId:D}?view=table&tab=details");
        await using var _ = context;

        var rows = page.Locator($"{TableRegion} tbody tr.tp-itinerary-item");
        Assert.True(await rows.CountAsync() >= 40);
        for (var row = 0; row < await rows.CountAsync(); row++)
        {
            Assert.Equal(6, await rows.Nth(row).GetByRole(AriaRole.Cell).CountAsync());
        }

        var minimum = await TripSurfaceProbes.TargetMinPxAsync(page);
        var targets = await TripSurfaceProbes.MeasureTargetsAsync(page, $"{TableRegion} .tp-itinerary-title-action, {TableRegion} .tp-itinerary-row-add");
        Assert.All(targets, target => Assert.True(target.Height >= minimum - 0.5, $"{target.Description} is {target.Height}px tall."));
        Assert.NotEmpty(await page.Locator("[data-testid='unassigned-item']").AllAsync());

        var overflow = await TripSurfaceProbes.MeasureOverflowAsync(page);
        Assert.False(overflow.Overflows, overflow.ToString());
    }

    // ===== Overview (US2) =====

    [SignedInAppUnderTestTheory]
    [InlineData(360)]
    [InlineData(768)]
    [InlineData(1280)]
    public async Task Overview_HasTheTitleFirst_ThenDatesCountsTabsAndCards(int width)
    {
        var (context, page) = await OpenAsync(width, 900, TripPath("tab=overview"));
        await using var _ = context;
        await Assertions.Expect(page.Locator(".trip-counts")).ToBeVisibleAsync();

        var layout = await page.EvaluateAsync<double[]>("""
            () => {
                const top = s => document.querySelector(s).getBoundingClientRect().top;
                const size = s => parseFloat(getComputedStyle(document.querySelector(s)).fontSize);
                const headings = [...document.querySelectorAll('main h2, main h3, .trip-overview h2')].map(e => parseFloat(getComputedStyle(e).fontSize));
                return [top('main h1, h1'), top('.trip-travel-dates'), top('.trip-counts'), top('nav.trip-detail-tabs'), top('.trip-legs-card'), size('h1'), Math.max(...headings, 0)];
            }
            """);
        Assert.True(layout[0] < layout[1] && layout[1] < layout[2] && layout[2] < layout[3] && layout[3] < layout[4], $"Unexpected order of title, dates, counts, tabs, cards: {string.Join(", ", layout.Take(5))}.");
        Assert.True(layout[5] > layout[6], $"The title ({layout[5]}px) must be the largest text; the biggest heading is {layout[6]}px.");
        Assert.Contains("Bricolage Grotesque", await page.Locator("h1").First.EvaluateAsync<string>("e => getComputedStyle(e).fontFamily"), StringComparison.Ordinal);

        var chips = await page.Locator(".trip-counts .tp-count-chip").AllTextContentsAsync();
        Assert.Matches(@"^\d+ legs?$", chips[0].Trim());
        Assert.Matches(@"^\d+ items?$", chips[1].Trim());
        await Assertions.Expect(page.Locator(".trip-counts .tp-count-chip svg").First).ToBeVisibleAsync();

        var overflow = await TripSurfaceProbes.MeasureOverflowAsync(page);
        Assert.False(overflow.Overflows, overflow.ToString());
    }

    [SignedInAppUnderTestTheory]
    [InlineData(320, false)]
    [InlineData(360, false)]
    [InlineData(320, true)]
    public async Task Overview_TabsAndMenus_AreTouchSizedAndWrap_AndTheCurrentTabHasAnEdge(int width, bool largeText)
    {
        var (context, page) = await OpenAsync(width, 900, TripPath("tab=overview"));
        await using var _ = context;
        if (largeText)
        {
            await TripSurfaceProbes.ScaleTextAsync(page);
        }

        var minimum = await TripSurfaceProbes.TargetMinPxAsync(page);
        var targets = await TripSurfaceProbes.MeasureTargetsAsync(page,
            "nav.trip-detail-tabs a, [data-testid='trip-add-menu'] > button, [data-testid='trip-more-menu'] > button, .trip-summary-card a.btn");
        Assert.True(targets.Count >= 5, "Expected the three tabs plus the header actions.");
        Assert.All(targets, target => Assert.True(target.Height >= minimum - 0.5, $"{target.Description} is {target.Height}px tall (minimum {minimum}px)."));

        var current = page.Locator("nav.trip-detail-tabs [aria-current='page']");
        await Assertions.Expect(current).ToHaveCountAsync(1);
        Assert.Contains("inset", await current.EvaluateAsync<string>("e => getComputedStyle(e).boxShadow"), StringComparison.Ordinal);

        var overflow = await TripSurfaceProbes.MeasureOverflowAsync(page);
        Assert.False(overflow.Overflows, $"largeText={largeText}: {overflow}");
    }

    [SignedInAppUnderTestFact]
    public async Task Overview_ItineraryToolbars_AreTouchSizedOnAPhone()
    {
        var (context, page) = await OpenAsync(360, 900, TripPath("view=timeline&tab=details"));
        await using var _ = context;
        await Assertions.Expect(page.GetByRole(AriaRole.Group, new() { Name = "Step timeline by day" })).ToBeVisibleAsync();

        var minimum = await TripSurfaceProbes.TargetMinPxAsync(page);
        var targets = await TripSurfaceProbes.MeasureTargetsAsync(page,
            "[aria-label='Itinerary view'] a, [aria-label='Step timeline by day'] button, button[aria-label='Jump to date in the trip']");
        Assert.True(targets.Count >= 5);
        Assert.All(targets, target => Assert.True(target.Height >= minimum - 0.5, $"{target.Description} is {target.Height}px tall (minimum {minimum}px)."));
    }

    [SignedInDataFact]
    public async Task Overview_WrapsALongTitle_KeepsAnUnbrokenDescriptionInside_AndShowsZeroCounts()
    {
        var name = $"E2E 049 {string.Join(' ', Enumerable.Repeat("Wandering through the long coast road", 5))}"[..150];
        var description = new string('d', 80);
        await using var trip = await TripSurfaceTestData.CreateTripAsync(browsers, name, description);

        foreach (var (width, largeText) in new[] { (360, false), (768, false), (320, false), (320, true) })
        {
            var (context, page) = await OpenAsync(width, 900, $"/trips/{trip.TripId:D}?tab=overview");
            await using var _ = context;
            if (largeText)
            {
                await TripSurfaceProbes.ScaleTextAsync(page);
            }

            var title = page.Locator("h1").First;
            await Assertions.Expect(title).ToHaveAttributeAsync("title", name);
            var lines = await title.EvaluateAsync<double>("e => { const s = getComputedStyle(e); return e.getBoundingClientRect().height / parseFloat(s.lineHeight); }");
            Assert.True(lines <= (width < 768 ? 3.05 : 2.05), $"The title takes {lines:0.0} lines at {width}px (largeText={largeText}).");
            Assert.True(await title.EvaluateAsync<bool>("e => e.scrollHeight <= e.clientHeight + 1 || getComputedStyle(e).webkitLineClamp !== 'none'"));

            var chips = (await page.Locator(".trip-counts .tp-count-chip").AllTextContentsAsync()).Select(text => text.Trim()).ToArray();
            Assert.Equal(["0 legs", "0 items"], chips);
            await Assertions.Expect(page.Locator(".trip-legs-card, .trip-overview").First).ToContainTextAsync("Add");

            var overflow = await TripSurfaceProbes.MeasureOverflowAsync(page);
            Assert.False(overflow.Overflows, $"{width}px largeText={largeText}: {overflow}");
        }
    }

    // ===== Map (US5) =====

    private static async Task WaitForMapSectionAsync(IPage page)
    {
        await page.Locator("section[aria-label='Trip map'] .card-body[aria-busy='false']").WaitForAsync(new() { Timeout = 30_000 });
    }

    [SignedInAppUnderTestTheory]
    [InlineData(320, false)]
    [InlineData(360, false)]
    [InlineData(320, true)]
    public async Task Map_KeepsItsNamesAndStates_AndDoesNotScrollSideways(int width, bool largeText)
    {
        var (context, page) = await OpenAsync(width, 800, TripPath("tab=map"));
        await using var _ = context;
        if (largeText)
        {
            await TripSurfaceProbes.ScaleTextAsync(page);
        }

        await WaitForMapSectionAsync(page);
        await Assertions.Expect(page.GetByRole(AriaRole.Region, new() { Name = "Trip map" })).ToBeVisibleAsync();
        await Assertions.Expect(page.GetByRole(AriaRole.Button, new() { Name = "Refresh map" })).ToBeVisibleAsync();
        var hasCanvas = await page.Locator(".tp-map-canvas.tp-trip-map").CountAsync() == 1;
        if (hasCanvas)
        {
            Assert.Equal("Map of trip locations", await page.Locator(".tp-map-canvas").GetAttributeAsync("aria-label"));
        }
        else
        {
            await Assertions.Expect(page.Locator("section[aria-label='Trip map'] [role='status'], section[aria-label='Trip map'] [role='alert']")).ToHaveCountAsync(1);
        }

        var overflow = await TripSurfaceProbes.MeasureOverflowAsync(page);
        Assert.False(overflow.Overflows, $"largeText={largeText}: {overflow}");
    }

    [SignedInDataFact]
    public async Task Map_FitsThePhoneAndTheDesktop_WhenLocationsResolve()
    {
        var (phone, phonePage) = await OpenAsync(360, 640, TripPath("tab=map"));
        await using var _ = phone;
        await WaitForMapSectionAsync(phonePage);
        if (await phonePage.Locator(".tp-map-canvas.tp-trip-map").CountAsync() == 0)
        {
            throw new DataUnavailableException("The fixture trip has no locations that resolve to coordinates in this environment (no geocoding), so no map renders; the harness cases cover the map.");
        }

        var canvas = (await phonePage.Locator(".tp-map-canvas").BoundingBoxAsync())!;
        Assert.True(canvas.Height >= 320 && canvas.Height <= 640, $"The map is {canvas.Height}px tall at 360x640.");

        // Keyboard: Tab enters and leaves the map without a trap.
        await phonePage.Locator("button[aria-label='Refresh map']").FocusAsync();
        var inside = 0;
        var left = false;
        for (var press = 0; press < 12; press++)
        {
            await phonePage.Keyboard.PressAsync("Tab");
            if (await phonePage.EvaluateAsync<bool>("() => !!document.activeElement?.closest('.tp-map-canvas')"))
            {
                inside++;
            }
            else if (inside > 0)
            {
                left = true;
                break;
            }
        }

        Assert.True(inside > 0 && left, $"Tab stops inside the map: {inside}; left again: {left}.");

        // The 047 bottom bar stays on top of the map: with the map scrolled underneath it, the bar's center belongs to the bar.
        await phonePage.Locator(".tp-map-canvas").ScrollIntoViewIfNeededAsync();
        var onBar = await phonePage.EvaluateAsync<bool>("""
            () => { const b = document.querySelector('#quick-nav').getBoundingClientRect(); const e = document.elementFromPoint(b.left + b.width / 2, b.top + b.height / 2); return !!e?.closest('#quick-nav'); }
            """);
        Assert.True(onBar, "The map covers the bottom bar.");

        var (desktop, desktopPage) = await OpenAsync(1280, 800, TripPath("tab=map"));
        await using var __ = desktop;
        await WaitForMapSectionAsync(desktopPage);
        Assert.True((await desktopPage.Locator(".tp-map-canvas").BoundingBoxAsync())!.Height >= 480);

        // An open Add menu sits above the map controls.
        await desktopPage.Locator("[data-testid='trip-add-menu'] > button").ClickAsync();
        var menuOnTop = await desktopPage.EvaluateAsync<bool>("""
            () => { const m = document.querySelector('[data-testid="trip-add-menu"] .dropdown-menu').getBoundingClientRect(); const e = document.elementFromPoint(m.left + m.width / 2, m.top + m.height / 2); return !!e?.closest('[data-testid="trip-add-menu"]'); }
            """);
        Assert.True(menuOnTop, "The Add menu is covered by the map.");
    }

    // ===== Timeline (US4) =====

    private static Task WaitForTimelineAsync(IPage page) =>
        page.Locator(".ttl-item").First.WaitForAsync(new() { State = WaitForSelectorState.Attached, Timeout = 60_000 });

    [SignedInAppUnderTestTheory]
    [InlineData(360, 168)]
    [InlineData(1280, 220)]
    public async Task Timeline_UsesTheCssLabelColumn_AndKeepsTheTrackGeometry(int width, int labelWidth)
    {
        var (context, page) = await OpenAsync(width, 900, TripPath("view=timeline&tab=details"));
        await using var _ = context;
        await WaitForTimelineAsync(page);

        Assert.Equal($"{labelWidth}px", await page.Locator(".ttl").EvaluateAsync<string>("e => getComputedStyle(e).getPropertyValue('--ttl-label-w').trim()"));
        Assert.Equal(labelWidth, Math.Round((await page.Locator(".ttl-leg-label").First.BoundingBoxAsync())!.Width));
        Assert.Equal(1248, Math.Round((await page.Locator(".ttl-day").First.BoundingBoxAsync())!.Width));

        var frame = await page.Locator(".ttl-scroll").EvaluateAsync<double[]>("e => [e.clientWidth, e.scrollWidth]");
        Assert.True(frame[1] > frame[0], "The timeline track should scroll inside its own frame.");
        var overflow = await TripSurfaceProbes.MeasureOverflowAsync(page);
        Assert.False(overflow.Overflows, overflow.ToString());

        var type = await page.EvaluateAsync<double[]>("""
            () => {
                const d = getComputedStyle(document.querySelector('.ttl-day'));
                const h = getComputedStyle(document.querySelector('.ttl-hour'));
                return [parseFloat(d.fontSize), parseInt(d.fontWeight), parseFloat(h.fontSize), parseInt(h.fontWeight)];
            }
            """);
        Assert.True(type[0] > type[2] && type[1] > type[3], $"The day header ({type[0]}px/{type[1]}) must be larger and bolder than the hour labels ({type[2]}px/{type[3]}).");

        var lines = await page.EvaluateAsync<string[]>("""
            () => [getComputedStyle(document.querySelector('.ttl-day')).borderRightColor, getComputedStyle(document.querySelector('.ttl-hour')).borderRightColor]
            """);
        Assert.NotEqual(lines[0], lines[1]);
    }

    [SignedInAppUnderTestFact]
    public async Task TimelineChip_FocusRingIsInsideTheChip_NotClippedByTheScrollFrame()
    {
        var (context, page) = await OpenAsync(1280, 900, TripPath("view=timeline&tab=details"));
        await using var _ = context;
        await WaitForTimelineAsync(page);

        var onChip = false;
        for (var press = 0; press < 80 && !onChip; press++)
        {
            await page.Keyboard.PressAsync("Tab");
            onChip = await page.EvaluateAsync<bool>("() => !!document.activeElement?.classList.contains('ttl-item')");
        }

        Assert.True(onChip, "Keyboard focus never reached a timeline chip.");
        var ring = await page.EvaluateAsync<string[]>("() => { const s = getComputedStyle(document.activeElement); return [s.outlineStyle, s.outlineOffset, s.outlineWidth, s.filter]; }");
        Assert.Equal("solid", ring[0]);
        Assert.StartsWith("-", ring[1], StringComparison.Ordinal);
        Assert.Equal("none", ring[3]);
    }

    [SignedInDataFact]
    public async Task Timeline_OfAPastTrip_ShowsNoTodayMarker()
    {
        var (context, page) = await OpenAsync(1280, 900, TripPath("view=timeline&tab=details"));
        await using var _ = context;
        await Assertions.Expect(page.Locator(".ttl-day").First).ToBeVisibleAsync();

        var today = DateOnly.FromDateTime(DateTime.Now);
        var dates = await page.Locator(".ttl-day-label").AllTextContentsAsync();
        if (dates.Any(label => label.Contains("Today", StringComparison.Ordinal)))
        {
            throw new DataUnavailableException($"The fixture trip now spans today ({today:yyyy-MM-dd}); the past-trip case needs a trip that ended earlier.");
        }

        Assert.Equal(0, await page.Locator(".ttl-today").CountAsync());
        Assert.Equal(0, await page.Locator(".ttl-day[aria-current]").CountAsync());
    }

    [SignedInDataFact]
    public async Task Timeline_MarksTodayOnlyOnTodaysHeader_AndAgreesWithTheTodayShortcut()
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        await using var trip = await TripSurfaceTestData.CreateTripAsync(
            browsers, $"E2E 049 today {Guid.NewGuid():N}"[..24], "Throwaway trip for the trip surface checks (safe to delete)", today.AddDays(-1), today.AddDays(1));
        await trip.SeedBusyLegAsync(today.AddDays(-1), today.AddDays(1), itemCount: 2);

        var (context, page) = await OpenAsync(1280, 900, $"/trips/{trip.TripId:D}?view=timeline&tab=details");
        await using var _ = context;

        var marker = page.Locator(".ttl-today");
        await Assertions.Expect(marker).ToHaveCountAsync(1);
        await Assertions.Expect(marker).ToHaveTextAsync("Today");
        var markedDay = page.Locator(".ttl-day[aria-current='date']");
        await Assertions.Expect(markedDay).ToHaveCountAsync(1);
        var markedLabel = (await markedDay.Locator(".ttl-day-label").TextContentAsync())!.Replace("Today", string.Empty, StringComparison.Ordinal).Trim();

        await page.GetByRole(AriaRole.Button, new() { Name = "Jump to date in the trip" }).ClickAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Today", Exact = true }).ClickAsync();
        await Assertions.Expect(page.GetByRole(AriaRole.Button, new() { Name = "Jump to date in the trip" }))
            .ToContainTextAsync(markedLabel);
    }

    // ===== Reflow, fit, and the bottom bar (US7) =====

    private static string SectionPath(string section) => section switch
    {
        "overview" => TripPath("tab=overview"),
        "table" => TripPath("view=table&tab=details"),
        "timeline" => TripPath("view=timeline&tab=details"),
        "map" => TripPath("tab=map"),
        _ => "/trips"
    };

    private static async Task WaitForSectionAsync(IPage page, string section)
    {
        switch (section)
        {
            case "overview":
                await Assertions.Expect(page.Locator(".trip-counts")).ToBeVisibleAsync();
                break;
            case "table":
                await page.Locator(TableRegion).First.WaitForAsync(new() { State = WaitForSelectorState.Attached, Timeout = 30_000 });
                break;
            case "timeline":
                await WaitForTimelineAsync(page);
                break;
            case "map":
                await WaitForMapSectionAsync(page);
                break;
            default:
                await Assertions.Expect(page.Locator("[data-testid='trip-scope-switch']")).ToBeVisibleAsync();
                break;
        }
    }

    public static TheoryData<string, int, bool> ReflowMatrix()
    {
        var data = new TheoryData<string, int, bool>();
        foreach (var section in new[] { "overview", "table", "timeline", "map" })
        {
            foreach (var width in new[] { 320, 360, 768, 1280 })
            {
                data.Add(section, width, false);
            }

            data.Add(section, 320, true);
        }

        return data;
    }

    [SignedInAppUnderTestTheory]
    [MemberData(nameof(ReflowMatrix))]
    public async Task Section_HasNoPageLevelSidewaysScroll_AtThePhoneAndDesktopWidths(string section, int width, bool largeText)
    {
        var (context, page) = await OpenAsync(width, width < 768 ? 800 : 900, SectionPath(section));
        await using var _ = context;
        if (largeText)
        {
            await TripSurfaceProbes.ScaleTextAsync(page);
        }

        await WaitForSectionAsync(page, section);
        var overflow = await TripSurfaceProbes.MeasureOverflowAsync(page);
        Assert.False(overflow.Overflows, $"{section} at {width}px (largeText={largeText}): {overflow}");
    }

    [SignedInAppUnderTestTheory]
    [InlineData("table", 992)]
    [InlineData("timeline", 992)]
    [InlineData("map", 992)]
    [InlineData("table", 800)]
    [InlineData("timeline", 800)]
    [InlineData("map", 800)]
    public async Task Section_FitsTheContentArea_BesideTheSidebarAndWithTheDrawerToggle(string section, int width)
    {
        var (context, page) = await OpenAsync(width, 900, SectionPath(section));
        await using var _ = context;
        await WaitForSectionAsync(page, section);

        var overflow = await TripSurfaceProbes.MeasureOverflowAsync(page);
        Assert.False(overflow.Overflows, $"{section} at {width}px: {overflow}");

        // The content area ends where the viewport ends: nothing the section draws is wider than its container.
        var wider = await page.EvaluateAsync<string[]>("""
            () => {
                const area = document.querySelector('.app-content').getBoundingClientRect();
                return [...document.querySelectorAll('.app-content .card, .app-content .tp-map-canvas, .app-content .ttl-scroll, .app-content .tp-itinerary-table-region')]
                    .filter(e => e.getBoundingClientRect().right > area.right + 1)
                    .map(e => e.className.toString().slice(0, 40));
            }
            """);
        Assert.True(wider.Length == 0, $"At {width}px these reach past the content area: {string.Join(", ", wider)}.");
    }

    [SignedInAppUnderTestTheory]
    [InlineData("overview")]
    [InlineData("table")]
    [InlineData("timeline")]
    [InlineData("map")]
    public async Task OnAPhone_TheLastElementOfEachSection_EndsAboveTheBottomBar(string section)
    {
        var (context, page) = await OpenAsync(360, 640, SectionPath(section));
        await using var _ = context;
        await WaitForSectionAsync(page, section);

        await page.EvaluateAsync("() => window.scrollTo(0, document.documentElement.scrollHeight)");
        await page.WaitForTimeoutAsync(300);
        var gap = await page.EvaluateAsync<double[]>("""
            () => {
                const bar = document.querySelector('#quick-nav').getBoundingClientRect();
                const flow = [...document.querySelectorAll('.app-content *')]
                    .filter(e => { const r = e.getBoundingClientRect(); return r.width > 0 && r.height > 0 && getComputedStyle(e).position !== 'fixed' && !e.closest('#quick-nav, .visually-hidden, [hidden]'); })
                    // Content inside an internal scroll region (the trip updates list) is clipped, not part of the page flow.
                    .filter(e => { for (let p = e.parentElement; p && !p.classList.contains('app-content'); p = p.parentElement) { const o = getComputedStyle(p).overflowY; if ((o === 'auto' || o === 'scroll') && p.scrollHeight > p.clientHeight + 1) return false; } return true; });
                const last = Math.max(...flow.map(e => e.getBoundingClientRect().bottom));
                return [bar.top, last, window.innerHeight - bar.top];
            }
            """);
        Assert.True(gap[1] <= gap[0] + 1, $"{section}: the last element ends at {gap[1]}px, under the bottom bar that starts at {gap[0]}px.");
    }

    // ===== Accessibility scans (US7) =====

    public static TheoryData<string, string, bool> ScanMatrix()
    {
        var data = new TheoryData<string, string, bool>();
        foreach (var section in new[] { "overview", "table", "timeline", "map", "trips" })
        {
            foreach (var theme in new[] { "light", "dark" })
            {
                data.Add(section, theme, false);
                data.Add(section, theme, true);
            }
        }

        return data;
    }

    [SignedInAppUnderTestTheory]
    [MemberData(nameof(ScanMatrix))]
    public async Task Section_HasNoSeriousOrCriticalAxeViolations(string section, string theme, bool wide)
    {
        var viewport = wide ? AccessibilityScanner.Wide : AccessibilityScanner.Narrow;
        var (context, page) = await OpenAsync(viewport.Width, viewport.Height, SectionPath(section), theme);
        await using var _ = context;
        await WaitForSectionAsync(page, section);

        var violations = await AccessibilityScanner.ScanPageAsync(page, $"{section} [{theme}, {viewport.Name} {viewport.Width}px]");

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    // ===== Conditions and print (US7) =====

    [SignedInAppUnderTestTheory]
    [InlineData("overview")]
    [InlineData("table")]
    [InlineData("timeline")]
    [InlineData("map")]
    public async Task OnAPhone_UnderForcedColors_BoundariesAndTheCurrentTabStayVisible(string section)
    {
        var (context, page) = await OpenAsync(360, 800, SectionPath(section));
        await using var _ = context;
        await WaitForSectionAsync(page, section);
        await page.EmulateMediaAsync(new PageEmulateMediaOptions { ForcedColors = ForcedColors.Active });

        var widths = await page.EvaluateAsync<string[]>("""
            () => {
                const border = (sel, side = 'Top') => { const e = document.querySelector(sel); return e ? sel + '=' + getComputedStyle(e)['border' + side + 'Width'] : null; };
                return [
                    border('nav.trip-detail-tabs [aria-current="page"]', 'Bottom'),
                    border('.tp-count-chip'),
                    border('.tp-itinerary-table-region.tp-itinerary-grouped tbody tr'),
                    border('.ttl-item'),
                    border('.tp-map-canvas'),
                    border('.leaflet-container .leaflet-popup-content-wrapper')
                ].filter(Boolean);
            }
            """);
        Assert.Contains(widths, w => w.StartsWith("nav.trip-detail-tabs [aria-current=\"page\"]=", StringComparison.Ordinal) && w.EndsWith("=3px", StringComparison.Ordinal));
        Assert.All(widths.Where(w => !w.StartsWith("nav.", StringComparison.Ordinal)), w => Assert.NotEqual("0px", w[(w.LastIndexOf('=') + 1)..]));
        Assert.Equal("solid", await page.Locator("nav.trip-detail-tabs [aria-current='page']").EvaluateAsync<string>("e => getComputedStyle(e).borderBottomStyle"));

        // Keyboard focus stays distinguishable on the first control.
        await page.Keyboard.PressAsync("Tab");
        await page.Keyboard.PressAsync("Tab");
        var outline = await page.EvaluateAsync<string[]>("() => { const s = getComputedStyle(document.activeElement); return [s.outlineStyle, s.outlineWidth]; }");
        Assert.NotEqual("none", outline[0]);
        Assert.NotEqual("0px", outline[1]);
    }

    [SignedInAppUnderTestTheory]
    [InlineData("overview")]
    [InlineData("table")]
    [InlineData("timeline")]
    [InlineData("map")]
    public async Task UnderReducedMotion_TheNewSurfacesRunNoTransition(string section)
    {
        var (context, page) = await OpenAsync(360, 800, SectionPath(section));
        await using var _ = context;
        await page.EmulateMediaAsync(new PageEmulateMediaOptions { ReducedMotion = ReducedMotion.Reduce });
        await WaitForSectionAsync(page, section);

        var running = await page.EvaluateAsync<string[]>("""
            () => [...document.querySelectorAll('.app-content .ttl-item, .app-content .tp-itinerary-table tbody tr, .app-content .tp-count-chip, .app-content .nav-link, .app-content .leaflet-bar a, .app-content .tp-map-marker, .app-content .ttl-today')]
                .filter(e => getComputedStyle(e).transitionDuration.split(',').some(d => parseFloat(d) * (d.trim().endsWith('ms') ? 0.001 : 1) > 0.001))
                .map(e => e.className.toString().slice(0, 40))
            """);
        Assert.True(running.Length == 0, $"{section}: transitions still run under reduced motion on {string.Join(", ", running.Distinct())}.");
        Assert.Equal(0, await page.EvaluateAsync<int>("() => document.getAnimations().filter(a => a.playState === 'running' && a.effect?.target?.closest?.('.ttl, .tp-itinerary-table-region, .tp-map-canvas, .trip-counts')).length"));
    }

    [SignedInAppUnderTestFact]
    public async Task ThePrintRoute_HasNoGroupedTableTodayMarkerOrCountChips()
    {
        var (context, page) = await OpenAsync(1280, 900, $"/trips/{E2EEnvironment.TripId:D}/print");
        await using var _ = context;
        await page.EmulateMediaAsync(new PageEmulateMediaOptions { Media = Media.Print });

        await Assertions.Expect(page.Locator("h1").First).ToBeVisibleAsync();
        Assert.Equal(0, await page.Locator(".tp-itinerary-grouped").CountAsync());
        Assert.Equal(0, await page.Locator(".ttl-today").CountAsync());
        Assert.Equal(0, await page.Locator(".tp-count-chip, .trip-counts").CountAsync());
    }

    [SignedInAppUnderTestFact]
    public async Task OnTheTripPage_PrintHidesTheTodayMarkerAndTheCountChips()
    {
        var (context, page) = await OpenAsync(1280, 900, TripPath("tab=overview"));
        await using var _ = context;
        await Assertions.Expect(page.Locator(".trip-counts")).ToBeVisibleAsync();
        await page.EmulateMediaAsync(new PageEmulateMediaOptions { Media = Media.Print });

        Assert.Equal("none", await page.Locator(".trip-counts").EvaluateAsync<string>("e => getComputedStyle(e).display"));
    }
}
