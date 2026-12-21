using Microsoft.Playwright;
using TripPlanner.E2E.Tests.Infrastructure;
using Xunit;

namespace TripPlanner.E2E.Tests;

/// <summary>
/// Feature 049: the trip surfaces measured in a real browser without signing in. A skeleton with the real markup
/// classes is added to the visitor home page, so the real stylesheets, tokens, and Blazor are present and the
/// computed styles are the ones a family would see. These need only a running app.
/// </summary>
[Trait("Category", "E2E")]
[Collection(BrowserFixture.CollectionName)]
public sealed class TripSurfacesHarnessTests(BrowserFixture browsers)
{
    private async Task<(IBrowserContext Context, IPage Page)> OpenSkeletonAsync(int width, int height, string theme, string html)
    {
        var (context, page) = await browsers.NewPageAsync(new ViewportScenario("harness", width, height));
        await TripSurfaceProbes.SetThemeAsync(context, page, theme);
        await TripSurfaceProbes.InjectSkeletonAsync(page, html);
        return (context, page);
    }

    [AppUnderTestTheory]
    [InlineData("light")]
    [InlineData("dark")]
    public async Task Harness_AppliesTheRealTokens_ToAnInjectedSkeleton(string theme)
    {
        var (context, page) = await OpenSkeletonAsync(360, 800, theme,
            """<div class="ttl"><div class="ttl-lane"><button type="button" class="ttl-item tp-item-teal"><span class="ttl-item-title">Chip</span></button></div></div>""");
        await using var _ = context;

        var primary = await page.EvaluateAsync<string>("() => getComputedStyle(document.documentElement).getPropertyValue('--tp-primary').trim()");
        var chipBackground = await TripSurfaceProbes.ResolveColorAsync(page, "#probe-skeleton .ttl-item", "backgroundColor");

        Assert.False(string.IsNullOrWhiteSpace(primary));
        Assert.Equal(1.0, chipBackground.A);
        // The theme decides the chip tint: the Day and Night fills differ, so the cookie and the scheme both reached the page.
        var other = theme == "light" ? "dark" : "light";
        var (otherContext, otherPage) = await OpenSkeletonAsync(360, 800, other,
            """<div class="ttl"><div class="ttl-lane"><button type="button" class="ttl-item tp-item-teal"><span class="ttl-item-title">Chip</span></button></div></div>""");
        await using var __ = otherContext;
        var otherBackground = await TripSurfaceProbes.ResolveColorAsync(otherPage, "#probe-skeleton .ttl-item", "backgroundColor");
        Assert.NotEqual(chipBackground, otherBackground);
    }

    // ===== Itinerary table (US3) =====

    private const string TableSkeleton = """
        <div class="tp-itinerary-table-region tp-itinerary-grouped" role="region" aria-label="Itinerary table" tabindex="0"><div class="tp-itinerary-leg-card"><table class="tp-itinerary-table" role="table">
        <caption class="visually-hidden">Arrival</caption>
        <colgroup><col class="tp-column-title"><col class="tp-column-location"><col class="tp-column-start"><col class="tp-column-end"><col class="tp-column-confirmation"><col class="tp-column-cost"></colgroup>
        <thead role="rowgroup"><tr role="row"><th scope="col" role="columnheader">Title</th><th scope="col" role="columnheader">Location</th><th scope="col" role="columnheader">Start</th><th scope="col" role="columnheader">End</th><th scope="col" role="columnheader">Confirmation</th><th scope="col" role="columnheader">Cost</th></tr></thead>
        <tbody role="rowgroup">
        <tr class="tp-itinerary-item" role="row"><td role="cell" data-label="Title"><span class="tp-itinerary-item-title"><a class="tp-itinerary-title-action" href="#" aria-label="Edit item Walk">Walk</a></span></td><td role="cell" data-label="Location"></td><td role="cell" data-label="Start">Jul 16, 9:00 AM</td><td role="cell" data-label="End">Jul 16, 10:00 AM</td><td role="cell" data-label="Confirmation"></td><td role="cell" data-label="Cost">$12.00</td></tr>
        <tr class="tp-itinerary-item" role="row"><td role="cell" data-label="Title"><span class="tp-itinerary-item-title"><a class="tp-itinerary-title-action" href="#" aria-label="Edit item Dinner">Dinner</a></span></td><td role="cell" data-label="Location">1 Market Street</td><td role="cell" data-label="Start">Jul 16, 7:00 PM</td><td role="cell" data-label="End">Jul 16, 9:00 PM</td><td role="cell" data-label="Confirmation">C-204</td><td role="cell" data-label="Cost">$80.00</td></tr>
        </tbody></table></div></div>
        """;

    private static readonly string[] TableColumns = ["Title", "Location", "Start", "End", "Confirmation", "Cost"];

    [AppUnderTestTheory]
    [InlineData(360, false)]
    [InlineData(320, false)]
    [InlineData(320, true)]
    public async Task StackedTable_ExposesTheTableOnce_KeepsEmptyCellsInTheTree_AndDoesNotScrollSideways(int width, bool largeText)
    {
        var (context, page) = await OpenSkeletonAsync(width, 800, "light", TableSkeleton);
        await using var _ = context;
        if (largeText)
        {
            await TripSurfaceProbes.ScaleTextAsync(page);
        }

        var skeleton = page.Locator("#probe-skeleton");
        await Assertions.Expect(skeleton.GetByRole(AriaRole.Table)).ToHaveCountAsync(1);
        await Assertions.Expect(skeleton.GetByRole(AriaRole.Columnheader)).ToHaveCountAsync(6);
        var itemRows = skeleton.Locator("tbody tr");
        await Assertions.Expect(itemRows).ToHaveCountAsync(2);
        for (var row = 0; row < 2; row++)
        {
            await Assertions.Expect(itemRows.Nth(row).GetByRole(AriaRole.Cell)).ToHaveCountAsync(6);
        }

        // The empty Location cell is still the second cell, so Start is still the third.
        Assert.Equal("Jul 16, 9:00 AM", (await itemRows.Nth(0).GetByRole(AriaRole.Cell).Nth(2).TextContentAsync())?.Trim());

        var overflow = await TripSurfaceProbes.MeasureOverflowAsync(page, "#probe-skeleton");
        Assert.False(overflow.Overflows, overflow.ToString());
    }

    [AppUnderTestFact]
    public async Task StackedTable_AccessibilityTree_NamesEachCellByItsValue_NotByItsVisualCaption()
    {
        var (context, page) = await OpenSkeletonAsync(360, 800, "light", TableSkeleton);
        await using var _ = context;

        var tree = await TripSurfaceProbes.ReadAccessibilityTreeAsync(page);
        var byId = tree.ToDictionary(node => node.NodeId);
        var table = Assert.Single(tree, node => node.Role == "table");

        IEnumerable<TripSurfaceProbes.AxNode> Descendants(TripSurfaceProbes.AxNode node) =>
            node.ChildIds.Where(byId.ContainsKey).Select(id => byId[id]).SelectMany(child => Descendants(child).Prepend(child));

        var cells = Descendants(table).Where(node => node.Role == "cell").ToList();
        Assert.Equal(12, cells.Count);
        Assert.Equal(6, Descendants(table).Count(node => node.Role == "columnheader"));
        foreach (var cell in cells)
        {
            Assert.DoesNotContain(TableColumns, column => cell.Name.StartsWith(column + " ", StringComparison.Ordinal) && column != "Title");
        }
    }

    [AppUnderTestTheory]
    [InlineData("light")]
    [InlineData("dark")]
    public async Task StackedTable_HasNoSeriousOrCriticalViolations(string theme)
    {
        var (context, page) = await OpenSkeletonAsync(360, 800, theme, TableSkeleton);
        await using var _ = context;

        var violations = (await AccessibilityScanner.ScanPageAsync(page, $"Stacked table [{theme}, 360px]"))
            .Where(line => line.Contains("probe-skeleton", StringComparison.Ordinal))
            .ToList();

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    [AppUnderTestFact]
    public async Task Table_FromTabletWidth_IsARealCalmTable()
    {
        var (context, page) = await OpenSkeletonAsync(768, 900, "light", TableSkeleton);
        await using var _ = context;

        Task<string> Style(string selector, string property) =>
            page.EvaluateAsync<string>("([s, p]) => getComputedStyle(document.querySelector(s))[p]", new object[] { selector, property });

        static double Px(string value) => double.Parse(value.Replace("px", string.Empty, StringComparison.Ordinal), System.Globalization.CultureInfo.InvariantCulture);

        Assert.Equal("table", await Style("#probe-skeleton table", "display"));
        Assert.Equal(TableColumns, await page.Locator("#probe-skeleton thead th").AllTextContentsAsync());
        Assert.Equal("688px", await Style("#probe-skeleton table", "minWidth"));
        Assert.True(Px(await Style("#probe-skeleton thead th", "fontSize")) >= 14);
        Assert.Equal("600", await Style("#probe-skeleton thead th", "fontWeight"));
        Assert.Equal("none", await Style("#probe-skeleton thead th", "textTransform"));
        Assert.True(Px(await Style("#probe-skeleton tbody td", "paddingTop")) >= 12);
        Assert.Contains("tabular-nums", await Style("#probe-skeleton td[data-label='Start']", "fontVariantNumeric"), StringComparison.Ordinal);
        Assert.Contains("tabular-nums", await Style("#probe-skeleton td[data-label='Cost']", "fontVariantNumeric"), StringComparison.Ordinal);

        var first = await TripSurfaceProbes.ResolveColorAsync(page, "#probe-skeleton tbody tr:nth-child(1)", "backgroundColor");
        var second = await TripSurfaceProbes.ResolveColorAsync(page, "#probe-skeleton tbody tr:nth-child(2)", "backgroundColor");
        Assert.Equal(first, second);

        var region = await page.Locator("#probe-skeleton .tp-itinerary-table-region").EvaluateAsync<double[]>("e => [e.clientWidth, e.scrollWidth]");
        Assert.True(region[1] <= region[0], $"The table scrolls inside its region at 768px ({region[1]} > {region[0]}).");
    }

    // ===== Map (US5) =====

    private sealed record MapPoint(string Title, string Location, string EditUrl, double Latitude, double Longitude);

    private static readonly MapPoint Paris = new("Paris", "Louvre, Paris", "/trips/00000000-0000-0000-0000-000000000000/items/00000000-0000-0000-0000-000000000001/edit", 48.86, 2.34);

    /// <summary>Opens the visitor page, lets the real <c>tripMap.js</c> build a trip map in a trip-map canvas, and exposes the Leaflet map as <c>window.probeMap</c>.</summary>
    private async Task<(IBrowserContext Context, IPage Page)> OpenMapAsync(int width, int height, string theme, MapPoint point)
    {
        var (context, page) = await browsers.NewPageAsync(new ViewportScenario("map", width, height));
        await TripSurfaceProbes.SetThemeAsync(context, page, theme);
        await page.RouteAsync("https://*.tile.openstreetmap.org/**", route => route.AbortAsync());
        await page.GotoAsync(E2EEnvironment.Url("/"));
        await page.WaitForFunctionAsync("() => !!window.Blazor");
        await page.EvaluateAsync("""
            async point => {
                const host = document.createElement('div');
                host.id = 'probe-skeleton';
                host.style.paddingTop = '5rem'; // clear of the page's own fixed menu button
                host.innerHTML = '<i id="tok-primary" style="color:var(--tp-primary)"></i><i id="tok-raised" style="color:var(--tp-surface-raised)"></i><i id="tok-overlay" style="color:var(--tp-surface-overlay)"></i><i id="tok-border" style="color:var(--tp-border)"></i>';
                const canvas = document.createElement('div');
                canvas.id = 'probe-map';
                canvas.className = 'tp-map-canvas tp-trip-map';
                canvas.setAttribute('aria-label', 'Map of trip locations');
                host.appendChild(canvas);
                document.body.prepend(host);
                window.mapModule = await import('/js/tripMap.js');
                // The first call loads Leaflet; the init hook is then in place before the map under test is created.
                const warm = document.createElement('div');
                warm.style.cssText = 'height:100px;width:100px';
                document.body.appendChild(warm);
                const warmHandle = await window.mapModule.init(warm, []);
                window.mapModule.dispose(warmHandle);
                warm.remove();
                window.L.Map.addInitHook(function () { if (this.getContainer().id === 'probe-map') window.probeMap = this; });
                await window.mapModule.init(canvas, [point]);
            }
            """, new { title = point.Title, location = point.Location, editUrl = point.EditUrl, latitude = point.Latitude, longitude = point.Longitude });
        return (context, page);
    }

    [AppUnderTestTheory]
    [InlineData(320, 640, "light")]
    [InlineData(360, 640, "dark")]
    [InlineData(1280, 800, "light")]
    [InlineData(1280, 800, "dark")]
    public async Task TripMap_FrameControlsPopupAndAttribution_UseTheTokens_AndFitTheScreen(int width, int height, string theme)
    {
        var (context, page) = await OpenMapAsync(width, height, theme, Paris);
        await using var _ = context;
        var phone = width < 768;

        var canvas = (await page.Locator("#probe-map").BoundingBoxAsync())!;
        Assert.True(phone ? canvas.Height is >= 320 and <= 640 : canvas.Height >= 480, $"The map is {canvas.Height}px tall at {width}x{height}.");
        Assert.Equal("hidden", await page.Locator("#probe-map").EvaluateAsync<string>("e => getComputedStyle(e).overflow"));
        Assert.Equal("1px", await page.Locator("#probe-map").EvaluateAsync<string>("e => getComputedStyle(e).borderTopWidth"));
        Assert.Equal("8px", await page.Locator("#probe-map").EvaluateAsync<string>("e => getComputedStyle(e).borderTopLeftRadius"));
        Assert.Equal(
            await TripSurfaceProbes.ResolveColorAsync(page, "#tok-border", "color"),
            await TripSurfaceProbes.ResolveColorAsync(page, "#probe-map", "borderTopColor"));

        var zoomIn = page.Locator(".leaflet-control-zoom-in");
        var zoom = (await zoomIn.BoundingBoxAsync())!;
        Assert.True(phone ? zoom.Width >= 44 && zoom.Height >= 44 : zoom.Width >= 24 && zoom.Height >= 24, $"The zoom button is {zoom.Width}x{zoom.Height}.");
        Assert.Equal(
            await TripSurfaceProbes.ResolveColorAsync(page, "#tok-raised", "color"),
            await TripSurfaceProbes.ResolveColorAsync(page, ".leaflet-control-zoom-in", "backgroundColor"));

        Assert.Contains("OpenStreetMap", await page.Locator(".leaflet-control-attribution").TextContentAsync(), StringComparison.Ordinal);
        Assert.Equal("https://www.openstreetmap.org/copyright", await page.Locator(".leaflet-control-attribution a[href*='openstreetmap']").GetAttributeAsync("href"));

        await page.Locator(".leaflet-marker-icon").ClickAsync();
        var popup = page.Locator(".leaflet-popup");
        await Assertions.Expect(popup).ToBeVisibleAsync();
        await page.WaitForTimeoutAsync(400);
        Assert.Equal(
            await TripSurfaceProbes.ResolveColorAsync(page, "#tok-overlay", "color"),
            await TripSurfaceProbes.ResolveColorAsync(page, ".leaflet-popup-content-wrapper", "backgroundColor"));
        Assert.Contains("Paris", await popup.Locator(".fw-semibold").TextContentAsync(), StringComparison.Ordinal);
        Assert.Contains("Louvre, Paris", await popup.Locator(".text-secondary").TextContentAsync(), StringComparison.Ordinal);
        var link = popup.GetByRole(AriaRole.Link, new() { Name = "Open item" });
        await Assertions.Expect(link).ToHaveAttributeAsync("href", Paris.EditUrl);

        var map = (await page.Locator("#probe-map").BoundingBoxAsync())!;
        var box = (await page.Locator(".leaflet-popup-content-wrapper").BoundingBoxAsync())!;
        Assert.True(box.X >= map.X - 1 && box.X + box.Width <= map.X + map.Width + 1, $"The popup ({box.X}..{box.X + box.Width}) does not fit the map ({map.X}..{map.X + map.Width}).");
        var close = (await page.Locator(".leaflet-popup-close-button").BoundingBoxAsync())!;
        var linkBox = (await link.BoundingBoxAsync())!;
        Assert.True(phone ? close.Width >= 44 && close.Height >= 44 && linkBox.Height >= 44 : close.Width >= 20, $"Close is {close.Width}x{close.Height}, link is {linkBox.Height} tall.");
    }

    [AppUnderTestFact]
    public async Task TripMap_ShowsAnItemTitleThatLooksLikeMarkupAsLiteralText()
    {
        var hostile = Paris with { Title = "<img src=x onerror=alert(1)>", Location = "<b>bold</b>" };
        var (context, page) = await OpenMapAsync(360, 640, "light", hostile);
        await using var _ = context;
        var dialogs = new List<string>();
        page.Dialog += (_, dialog) => { dialogs.Add(dialog.Message); _ = dialog.DismissAsync(); };

        await page.Locator(".leaflet-marker-icon").ClickAsync();
        var content = page.Locator(".leaflet-popup-content");
        await Assertions.Expect(content).ToBeVisibleAsync();

        Assert.Equal("<img src=x onerror=alert(1)>", await content.Locator(".fw-semibold").TextContentAsync());
        Assert.Equal(0, await content.Locator("img, b").CountAsync());
        Assert.Empty(dialogs);
    }

    [AppUnderTestTheory]
    [InlineData(360, 640, "light")]
    [InlineData(360, 640, "dark")]
    [InlineData(1280, 800, "dark")]
    public async Task TripMap_Marker_IsATokenPinInA44pxBox_AnchoredAtItsTip_AndKeepsItsKeyboardBehavior(int width, int height, string theme)
    {
        var (context, page) = await OpenMapAsync(width, height, theme, Paris);
        await using var _ = context;

        var marker = page.Locator(".leaflet-marker-icon");
        await Assertions.Expect(marker).ToHaveCountAsync(1);
        await Assertions.Expect(marker).ToHaveClassAsync(new System.Text.RegularExpressions.Regex(@"\btp-map-marker\b"));
        var box = (await marker.BoundingBoxAsync())!;
        Assert.Equal(44, Math.Round(box.Width));
        Assert.Equal(44, Math.Round(box.Height));
        Assert.Equal("button", await marker.GetAttributeAsync("role"));
        Assert.Equal("0", await marker.GetAttributeAsync("tabindex"));
        Assert.Equal("Marker", await marker.GetAttributeAsync("aria-label"));

        // The pin's rotated bounding box ends at its tip, so the tip sits on the projected coordinate (the box's bottom center).
        var geometry = await page.EvaluateAsync<double[]>("""
            () => {
                const map = window.probeMap;
                const origin = document.querySelector('#probe-map').getBoundingClientRect();
                const anchor = map.latLngToContainerPoint([48.86, 2.34]);
                const pin = document.querySelector('.tp-map-pin').getBoundingClientRect();
                const container = document.querySelector('#probe-map');
                return [origin.left + container.clientLeft + anchor.x, origin.top + container.clientTop + anchor.y, pin.left + pin.width / 2, pin.bottom];
            }
            """);
        Assert.InRange(Math.Abs(geometry[2] - geometry[0]), 0, 1);
        Assert.InRange(Math.Abs(geometry[3] - geometry[1]), 0, 1);

        Assert.Equal(
            await TripSurfaceProbes.ResolveColorAsync(page, "#tok-primary", "color"),
            await TripSurfaceProbes.ResolveColorAsync(page, ".tp-map-pin", "backgroundColor"));
        Assert.Equal(
            await TripSurfaceProbes.ResolveColorAsync(page, "#tok-raised", "color"),
            await TripSurfaceProbes.ResolveColorAsync(page, ".tp-map-pin", "borderTopColor"));

        // The tile filter reaches the tile pane only (Night inverts tiles); the marker keeps its own colors.
        Assert.Equal("none", await marker.EvaluateAsync<string>("e => getComputedStyle(e).filter"));
        Assert.NotEqual("none", await page.Locator(".leaflet-tile-pane").EvaluateAsync<string>("e => getComputedStyle(e).filter"));

        // Click and Enter open the popup, as before; Space does not, and this feature does not add it.
        var popup = page.Locator(".leaflet-popup");
        await marker.ClickAsync();
        await Assertions.Expect(popup).ToHaveCountAsync(1);
        await page.EvaluateAsync("() => window.probeMap.closePopup()");
        await Assertions.Expect(popup).ToHaveCountAsync(0);

        await marker.FocusAsync();
        await page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(popup).ToHaveCountAsync(1);
        await page.EvaluateAsync("() => window.probeMap.closePopup()");
        await Assertions.Expect(popup).ToHaveCountAsync(0);

        await marker.FocusAsync();
        await page.Keyboard.PressAsync("Space");
        await page.WaitForTimeoutAsync(500);
        Assert.Equal(0, await popup.CountAsync());
    }

    [AppUnderTestFact]
    public async Task TripMap_ZoomButtonAndMarkerFocusShowARing_AndTabPassesThroughTheMap()
    {
        var (context, page) = await OpenMapAsync(360, 640, "light", Paris);
        await using var _ = context;

        var stops = new List<string>();
        var leftTheMap = false;
        for (var press = 0; press < 12; press++)
        {
            await page.Keyboard.PressAsync("Tab");
            var focused = await page.EvaluateAsync<string[]>("""
                () => { const e = document.activeElement; const s = getComputedStyle(e); return [e.className || e.tagName, s.outlineStyle, s.outlineWidth, e.closest('#probe-map') ? 'map' : 'page']; }
                """);
            if (focused[3] == "map")
            {
                stops.Add(focused[0]);
                Assert.Equal("solid", focused[1]);
                Assert.Equal("2px", focused[2]);
            }
            else if (stops.Count > 0)
            {
                leftTheMap = true;
            }
        }

        Assert.True(stops.Count >= 3, $"Expected the map container, zoom controls, and marker to take focus; got {stops.Count} map stops.");
        Assert.True(leftTheMap, "Focus never left the map: it is trapped.");
    }

    [AppUnderTestTheory]
    [InlineData("light")]
    [InlineData("dark")]
    public async Task TripMap_StaysBelowTheHeaderAndTheBottomBar_OnAPhone(string theme)
    {
        var (context, page) = await OpenMapAsync(360, 640, theme, Paris);
        await using var _ = context;

        // Probes placed over the map's attribution control (a map control away from the page's own fixed menu) at the bottom bar's and the header's stacking levels.
        var winners = await page.EvaluateAsync<string[]>("""
            () => {
                // Only the probes and the map are judged: the visitor page's own fixed chrome is taken out of the way.
                for (const child of document.body.children) if (child.id !== 'probe-skeleton') child.style.display = 'none';
                const zoom = document.querySelector('.leaflet-control-attribution').getBoundingClientRect();
                const x = zoom.left + zoom.width / 2, y = zoom.top + zoom.height / 2;
                const probe = (id, position, z) => {
                    const e = document.createElement('div');
                    e.id = id;
                    e.style.cssText = `position:${position};left:${zoom.left - 4}px;top:${zoom.top - 4}px;width:${zoom.width + 8}px;height:${zoom.height + 8}px;z-index:var(${z})`;
                    document.body.appendChild(e);
                    return e;
                };
                const bar = probe('bar-probe', 'fixed', '--tp-z-bottom-nav');
                const describe = e => { const chain = []; for (let p = e; p && chain.length < 5; p = p.parentElement) chain.push(p.tagName.toLowerCase() + '#' + p.id + '.' + String(p.className?.baseVal ?? p.className).slice(0, 30) + ' z=' + getComputedStyle(p).zIndex + ' pos=' + getComputedStyle(p).position); return chain.join(' < ') + ' @' + Math.round(x) + ',' + Math.round(y); };
                const first = document.elementFromPoint(x, y);
                const barZ = getComputedStyle(bar).zIndex;
                bar.remove();
                const header = probe('header-probe', 'fixed', '--tp-z-topbar');
                const second = document.elementFromPoint(x, y);
                header.remove();
                return [first?.id || describe(first) + ' barZ=' + barZ + ' iso=' + getComputedStyle(document.querySelector('#probe-map')).isolation, second?.id || describe(second)];
            }
            """);
        Assert.Equal("bar-probe", winners[0]);
        Assert.Equal("header-probe", winners[1]);
    }

    [AppUnderTestFact]
    public async Task TripMap_KeepsBoundaries_UnderForcedColors_AndAddsNoMotion_UnderReducedMotion()
    {
        var (context, page) = await OpenMapAsync(360, 640, "light", Paris);
        await using var _ = context;

        await page.EmulateMediaAsync(new PageEmulateMediaOptions { ForcedColors = ForcedColors.Active, ReducedMotion = ReducedMotion.Reduce });
        await page.Locator(".leaflet-marker-icon").ClickAsync();
        await Assertions.Expect(page.Locator(".leaflet-popup")).ToBeVisibleAsync();

        var styles = await page.EvaluateAsync<string[]>("""
            () => {
                const s = sel => getComputedStyle(document.querySelector(sel));
                return [s('#probe-map').borderTopWidth, s('#probe-map').borderTopStyle, s('.leaflet-control-zoom').borderTopWidth, s('.leaflet-popup-content-wrapper').borderTopWidth,
                        s('.tp-map-pin').borderTopWidth, s('.tp-map-pin').backgroundColor, s('.leaflet-control-zoom-in').transitionDuration, s('.tp-map-marker').transitionDuration];
            }
            """);
        Assert.Equal("1px", styles[0]);
        Assert.Equal("solid", styles[1]);
        Assert.NotEqual("0px", styles[2]);
        Assert.Equal("1px", styles[3]);
        Assert.Equal("3px", styles[4]);
        Assert.NotEqual("rgba(0, 0, 0, 0)", styles[5]);
        Assert.Equal("0s", styles[6]);
        Assert.StartsWith("0s", styles[7], StringComparison.Ordinal);
    }

    // ===== Timeline chips (US4) =====

    private static readonly string[] ItemColors =
        ["slate", "teal", "blue", "green", "gold", "orange", "red", "purple", "pink", "indigo", "cyan", "lime", "amber", "brown", "magenta", "navy"];

    /// <summary>One lane per swatch and backdrop: a chip over the plain lane (outside-leg, with its icon) and a chip over a leg band.</summary>
    private static string ChipSkeleton()
    {
        var html = new System.Text.StringBuilder("""<div class="ttl" style="--ttl-slot-w:26px;"><div class="ttl-scroll">""");
        foreach (var color in ItemColors)
        {
            html.Append(System.Globalization.CultureInfo.InvariantCulture, $"""<div class="ttl-lane" style="width:320px;min-height:3.75rem"><button type="button" id="chip-lane-{color}" class="ttl-item tp-item-{color} is-outside" style="left:20px;width:200px;top:.35rem" title="Lane {color}"><span class="ttl-item-type-icon">•</span><span class="ttl-item-title text-truncate">Lane {color}</span><span class="ttl-item-outside-icon" aria-hidden="true">!</span></button></div>""");
            html.Append(System.Globalization.CultureInfo.InvariantCulture, $"""<div class="ttl-lane" style="width:320px;min-height:3.75rem"><div class="ttl-leg-band" style="left:0;width:300px"></div><button type="button" id="chip-band-{color}" data-band="1" class="ttl-item tp-item-{color}" style="left:20px;width:200px;top:.35rem" title="Band {color}"><span class="ttl-item-type-icon">•</span><span class="ttl-item-title text-truncate">Band {color} with a very long title that must be cut off</span></button></div>""");
        }

        html.Append("</div></div>");
        return html.ToString();
    }

    private const string ContrastScript = """
        () => {
            const parse = s => { const c = document.createElement('canvas'); c.width = c.height = 1; const x = c.getContext('2d', { willReadFrequently: true }); x.fillStyle = '#000'; x.fillStyle = s; x.clearRect(0, 0, 1, 1); x.fillRect(0, 0, 1, 1); const d = x.getImageData(0, 0, 1, 1).data; return [d[0], d[1], d[2]]; };
            const lum = ([r, g, b]) => { const f = v => { v /= 255; return v <= 0.03928 ? v / 12.92 : Math.pow((v + 0.055) / 1.055, 2.4); }; return 0.2126 * f(r) + 0.7152 * f(g) + 0.0722 * f(b); };
            const ratio = (a, b) => { const x = lum(a), y = lum(b); return (Math.max(x, y) + 0.05) / (Math.min(x, y) + 0.05); };
            const lane = parse(getComputedStyle(document.querySelector('#probe-skeleton .ttl-scroll')).backgroundColor);
            const failures = [];
            let checked = 0;
            for (const chip of document.querySelectorAll('#probe-skeleton .ttl-item')) {
                const cs = getComputedStyle(chip);
                const fill = parse(cs.backgroundColor);
                const text = parse(getComputedStyle(chip.querySelector('.ttl-item-title')).color);
                const border = parse(cs.borderTopColor);
                const backdrop = chip.dataset.band === '1' ? parse(getComputedStyle(chip.parentElement.querySelector('.ttl-leg-band')).backgroundColor) : lane;
                const check = (what, value, needs) => { checked++; if (value < needs) failures.push(chip.id + ' ' + what + ' ' + value.toFixed(2) + ' < ' + needs); };
                check('title on fill', ratio(text, fill), 4.5);
                check('border on backdrop', ratio(border, backdrop), 3);
                if (chip.classList.contains('is-outside')) {
                    check('outside icon on fill', ratio(parse(getComputedStyle(chip.querySelector('.ttl-item-outside-icon')).color), fill), 3);
                    if (cs.outlineStyle !== 'dashed') failures.push(chip.id + ' outline is ' + cs.outlineStyle);
                }
            }
            return JSON.stringify({ checked, failures });
        }
        """;

    [AppUnderTestTheory]
    [InlineData(1280, "light")]
    [InlineData(1280, "dark")]
    [InlineData(360, "light")]
    [InlineData(360, "dark")]
    public async Task TimelineChips_AreReadableWithABoundary_ForEverySwatch(int width, string theme)
    {
        var (context, page) = await OpenSkeletonAsync(width, 900, theme, ChipSkeleton());
        await using var _ = context;

        var json = await page.EvaluateAsync<string>(ContrastScript);
        using var doc = System.Text.Json.JsonDocument.Parse(json);
        var failures = doc.RootElement.GetProperty("failures").EnumerateArray().Select(f => f.GetString()).ToList();
        Assert.True(doc.RootElement.GetProperty("checked").GetInt32() >= 16 * 5, "Not every chip was measured.");
        Assert.True(failures.Count == 0, $"[{theme} {width}px] " + string.Join("; ", failures));

        var longChip = page.Locator("#chip-band-teal");
        var title = longChip.Locator(".ttl-item-title");
        Assert.Equal("ellipsis", await title.EvaluateAsync<string>("e => getComputedStyle(e).textOverflow"));
        Assert.Equal("nowrap", await title.EvaluateAsync<string>("e => getComputedStyle(e).whiteSpace"));
        Assert.True((await longChip.BoundingBoxAsync())!.Height >= 24);
    }

    [AppUnderTestTheory]
    [InlineData("light")]
    [InlineData("dark")]
    public async Task TimelineChip_HoverAndFocusChangeTheBorder_WithARingInsideAndNoFilter(string theme)
    {
        var (context, page) = await OpenSkeletonAsync(1280, 900, theme, ChipSkeleton());
        await using var _ = context;
        var chip = page.Locator("#chip-band-blue");
        var text = await TripSurfaceProbes.ResolveColorAsync(page, "#chip-band-blue .ttl-item-title", "color");
        var rest = await TripSurfaceProbes.ResolveColorAsync(page, "#chip-band-blue", "borderTopColor");

        await chip.HoverAsync();
        var hover = await TripSurfaceProbes.ResolveColorAsync(page, "#chip-band-blue", "borderTopColor");
        Assert.NotEqual(rest, hover);
        Assert.Equal(text, hover);
        Assert.Equal("none", await chip.EvaluateAsync<string>("e => getComputedStyle(e).filter"));

        await page.Mouse.MoveAsync(0, 0);
        var focused = string.Empty;
        for (var press = 0; press < 6 && !focused.StartsWith("chip-", StringComparison.Ordinal); press++)
        {
            await page.Keyboard.PressAsync("Tab");
            focused = await page.EvaluateAsync<string>("() => document.activeElement?.id ?? ''");
        }

        Assert.StartsWith("chip-", focused, StringComparison.Ordinal);
        var ring = await page.EvaluateAsync<string[]>("() => { const s = getComputedStyle(document.activeElement); return [s.outlineStyle, s.outlineOffset, s.outlineWidth, s.filter]; }");
        Assert.Equal("solid", ring[0]);
        Assert.StartsWith("-", ring[1], StringComparison.Ordinal);
        Assert.Equal("2px", ring[2]);
        Assert.Equal("none", ring[3]);
    }

    // ===== Conditions: forced colors, reduced motion, large text (US7) =====

    private const string OverviewSkeleton = """
        <nav class="nav nav-tabs trip-detail-tabs mb-4" aria-label="Trip sections"><a class="nav-link" href="#">Overview</a><a class="nav-link active" aria-current="page" href="#">Itinerary Table</a><a class="nav-link" href="#">Itinerary Timeline</a><a class="nav-link" href="#">Map</a></nav>
        <ul class="list-unstyled d-flex flex-wrap gap-2" aria-label="Trip size"><li class="tp-count-chip"><span>12 legs</span></li><li class="tp-count-chip"><span>240 items</span></li></ul>
        <div class="ttl"><div class="ttl-scroll"><div class="ttl-lane" style="width:320px"><span class="ttl-day-label"><span class="ttl-today">Today</span></span><button type="button" id="cond-chip" class="ttl-item tp-item-teal" style="left:20px;width:200px;top:.35rem"><span class="ttl-item-title">Chip</span></button></div></div></div>
        """;

    [AppUnderTestFact]
    public async Task NewSurfaces_KeepVisibleBoundaries_UnderForcedColors()
    {
        var (context, page) = await OpenSkeletonAsync(360, 900, "light", OverviewSkeleton + TableSkeleton);
        await using var _ = context;
        await page.EmulateMediaAsync(new PageEmulateMediaOptions { ForcedColors = ForcedColors.Active });

        var styles = await page.EvaluateAsync<string[]>("""
            () => {
                const s = sel => getComputedStyle(document.querySelector('#probe-skeleton ' + sel));
                return [
                    s('tbody tr').borderTopWidth, s('tbody tr').borderTopStyle,
                    s('thead + tbody tr, tbody tr').borderTopWidth,
                    s('#cond-chip').borderTopWidth, s('#cond-chip').borderTopStyle,
                    s('.tp-count-chip').borderTopWidth, s('.tp-count-chip').borderTopStyle,
                    s('.nav-link[aria-current="page"]').borderBottomWidth, s('.nav-link[aria-current="page"]').borderBottomStyle,
                    s('.ttl-today').backgroundColor, s('.ttl-today').forcedColorAdjust
                ];
            }
            """);
        Assert.Equal(["1px", "solid"], styles[..2]);
        Assert.Equal("1px", styles[2]);
        Assert.Equal(["1px", "solid"], styles[3..5]);
        Assert.Equal(["1px", "solid"], styles[5..7]);
        Assert.Equal("3px", styles[7]);
        Assert.Equal("solid", styles[8]);
        Assert.NotEqual("rgba(0, 0, 0, 0)", styles[9]);
        Assert.Equal("none", styles[10]);

        // The Today pill is filled with the system highlight, the page canvas stays distinct from it.
        Assert.NotEqual(
            await TripSurfaceProbes.ResolveColorAsync(page, "#probe-skeleton .ttl-today", "backgroundColor"),
            await TripSurfaceProbes.ResolveColorAsync(page, "body", "backgroundColor"));
    }

    [AppUnderTestFact]
    public async Task NewSurfaces_HaveNoTransition_UnderReducedMotion()
    {
        var (context, page) = await OpenSkeletonAsync(360, 900, "light", OverviewSkeleton + TableSkeleton);
        await using var _ = context;
        await page.EmulateMediaAsync(new PageEmulateMediaOptions { ReducedMotion = ReducedMotion.Reduce });

        var durations = await page.EvaluateAsync<double[]>("""
            () => ['tbody tr', '#cond-chip', '.tp-count-chip', '.nav-link', '.tp-itinerary-title-action', '.ttl-today']
                .flatMap(sel => getComputedStyle(document.querySelector('#probe-skeleton ' + sel)).transitionDuration.split(',').map(d => parseFloat(d) * (d.trim().endsWith('ms') ? 0.001 : 1)))
            """);
        Assert.All(durations, d => Assert.True(d <= 0.001, $"A transition runs for {d}s under reduced motion."));
    }

    [AppUnderTestTheory]
    [InlineData(320, true)]
    [InlineData(320, false)]
    public async Task StackedCard_CountChips_AndTabs_DoNotScrollSideways(int width, bool largeText)
    {
        var (context, page) = await OpenSkeletonAsync(width, 900, "light", OverviewSkeleton + TableSkeleton);
        await using var _ = context;
        if (largeText)
        {
            await TripSurfaceProbes.ScaleTextAsync(page);
        }

        var overflow = await TripSurfaceProbes.MeasureOverflowAsync(page, "#probe-skeleton");
        Assert.False(overflow.Overflows, overflow.ToString());
    }
}
