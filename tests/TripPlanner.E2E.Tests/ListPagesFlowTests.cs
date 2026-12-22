using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using TripPlanner.E2E.Tests.Infrastructure;
using Xunit;

namespace TripPlanner.E2E.Tests;

/// <summary>
/// Feature 050: the Trips list, Favorites, Inbox drafts, and Inbox history on the signed-in account. These need a signed-in
/// storage state (see <see cref="E2EEnvironment.SignedInSkipReason"/>); without one they skip. Cases that need data the account
/// lacks use <see cref="ListPagesTestData"/> and skip with a reason when it cannot be created. Later phases append their cases here.
/// </summary>
[Trait("Category", "E2E")]
[Collection(BrowserFixture.CollectionName)]
public sealed class ListPagesFlowTests(BrowserFixture browsers)
{
    internal async Task<(IBrowserContext Context, IPage Page)> OpenAsync(int width, int height, string path, string theme = "light")
    {
        var (context, page) = await browsers.NewSignedInPageAsync(new ViewportScenario("flow", width, height));
        await TripSurfaceProbes.SetThemeAsync(context, page, theme);
        await page.GotoAsync(E2EEnvironment.Url(path));
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        return (context, page);
    }

    // ===== Scaffold: every page renders its standard header =====

    [SignedInAppUnderTestTheory]
    [InlineData("/trips", "Trips")]
    [InlineData("/favorites", "Favorites")]
    [InlineData("/inbox/drafts", "Review Draft Trip Items")]
    [InlineData("/inbox/history", "Inbox history")]
    public async Task ListPage_RendersItsStandardHeader_AtDesktopWidth(string path, string title)
    {
        var (context, page) = await OpenAsync(1280, 900, path);
        await using var _ = context;

        var heading = page.Locator("main h1, h1").First;
        await Assertions.Expect(heading).ToHaveTextAsync(title);
        Assert.Equal("18px", await heading.EvaluateAsync<string>("e => getComputedStyle(e).fontSize"));
        var band = await page.Locator("header.entry-page-heading").First.EvaluateAsync<double>("e => e.getBoundingClientRect().height");
        Assert.True(band >= 64, $"The header band on {path} is {band}px high.");
    }

    // ===== Trips list (US2) =====

    private sealed record CardBox(double Left, double Top, double Right, double Bottom)
    {
        public double Height => Bottom - Top;
    }

    private static async Task<IReadOnlyList<CardBox>> ReadCardsAsync(IPage page)
    {
        var json = await page.EvaluateAsync<string>("""
            () => JSON.stringify([...document.querySelectorAll('.trips-grid .trip-card')].map(c => {
                const r = c.getBoundingClientRect();
                return { l: r.left, t: r.top, r: r.right, b: r.bottom };
            }))
            """);
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.EnumerateArray()
            .Select(e => new CardBox(e.GetProperty("l").GetDouble(), e.GetProperty("t").GetDouble(), e.GetProperty("r").GetDouble(), e.GetProperty("b").GetDouble()))
            .ToList();
    }

    [SignedInAppUnderTestTheory]
    [InlineData(320, 1)]
    [InlineData(360, 1)]
    [InlineData(767, 1)]
    [InlineData(768, 2)]
    [InlineData(900, 2)]
    [InlineData(992, 3)]
    [InlineData(1280, 3)]
    public async Task TripsList_ShowsCardsInTheDashboardColumns_WithEqualHeightsAndATwelvePixelGap(int width, int columns)
    {
        foreach (var theme in TripSurfaceProbes.Themes)
        {
            var (context, page) = await OpenAsync(width, 900, "/trips", theme);
            await using var _ = context;

            var cards = await ReadCardsAsync(page);
            Assert.True(cards.Count >= columns, $"Only {cards.Count} trip cards, the account needs at least {columns} for this case.");

            var rows = cards.GroupBy(card => Math.Round(card.Top)).OrderBy(group => group.Key).Select(group => group.OrderBy(card => card.Left).ToList()).ToList();
            Assert.Equal(columns, rows[0].Count);
            foreach (var row in rows)
            {
                Assert.True(row.Max(card => card.Height) - row.Min(card => card.Height) < 1, $"{theme} {width}px: cards in one row differ in height: {string.Join(", ", row.Select(card => card.Height))}.");
                for (var index = 1; index < row.Count; index++)
                {
                    Assert.InRange(row[index].Left - row[index - 1].Right, 11.5, 12.5);
                }
            }

            for (var index = 1; index < rows.Count; index++)
            {
                Assert.InRange(rows[index][0].Top - rows[index - 1].Max(card => card.Bottom), 11.5, 12.5);
            }

            var dates = await page.Locator(".trips-grid .trip-card-name + p").First.EvaluateAsync<string>("e => getComputedStyle(e).fontVariantNumeric");
            Assert.Contains("tabular-nums", dates);
            Assert.Equal(0, await page.Locator(".trip-card .badge").Filter(new() { HasTextRegex = new Regex("in progress|upcoming|past", RegexOptions.IgnoreCase) }).CountAsync());
        }
    }

    [SignedInDataFact]
    public async Task TripsList_ClampsALongName_AtTwoLines_KeepsItsFullTextInTheTitle_AndStaysInsideTheCard()
    {
        await using var data = ListPagesTestData.Create(browsers);
        await data.AddTripsWithLongNamesAsync();

        foreach (var width in new[] { 360, 768, 1280 })
        {
            var (context, page) = await OpenAsync(width, 900, $"/trips?q={data.Token}");
            await using var _ = context;

            var cards = page.Locator(".trips-grid .trip-card");
            await Assertions.Expect(cards).ToHaveCountAsync(data.Trips.Count);
            foreach (var trip in data.Trips)
            {
                var card = cards.Filter(new() { Has = page.Locator($".trip-card-name[title='{trip.Name}']") });
                await Assertions.Expect(card).ToHaveCountAsync(1);
                var m = await card.Locator(".trip-card-name").EvaluateAsync<System.Text.Json.JsonElement>("""
                    e => {
                        const lh = parseFloat(getComputedStyle(e).lineHeight);
                        const card = e.closest('.trip-card').getBoundingClientRect();
                        const b = e.getBoundingClientRect();
                        return { lines: Math.round(e.clientHeight / lh), clamped: e.scrollHeight > e.clientHeight + 1,
                                 inside: b.left >= card.left - 1 && b.right <= card.right + 1, text: e.textContent, wide: e.scrollWidth > e.clientWidth + 1 };
                    }
                    """);
                Assert.Equal(2, m.GetProperty("lines").GetInt32());
                Assert.True(m.GetProperty("clamped").GetBoolean(), $"{width}px: the {trip.Name.Length}-character name is not clamped.");
                Assert.True(m.GetProperty("inside").GetBoolean());
                Assert.False(m.GetProperty("wide").GetBoolean(), $"{width}px: an unbroken name scrolls inside its heading.");
                Assert.Equal(trip.Name, m.GetProperty("text").GetString());
            }

            Assert.False((await TripSurfaceProbes.MeasureOverflowAsync(page)).Overflows);
        }
    }

    [SignedInAppUnderTestTheory]
    [InlineData(360)]
    [InlineData(1280)]
    public async Task TripsList_FieldsAndPager_AreTouchSized(int width)
    {
        foreach (var theme in TripSurfaceProbes.Themes)
        {
            var (context, page) = await OpenAsync(width, 900, "/trips", theme);
            await using var _ = context;

            var minimum = await TripSurfaceProbes.TargetMinPxAsync(page);
            var fields = await TripSurfaceProbes.MeasureTargetsAsync(page, "#trip-search, #trip-date-from, #trip-date-to, [data-testid='trip-scope-switch'] a, nav[aria-label='Trips pages'] a.btn");
            Assert.Equal(7, fields.Count);
            Assert.All(fields, field => Assert.True(field.Height >= minimum, $"{theme} {width}px: {field.Description} is {field.Height}px high."));
            var actions = await TripSurfaceProbes.MeasureTargetsAsync(page, ".trips-filter-action");
            Assert.Equal(2, actions.Count);
            Assert.All(actions, action => Assert.True(action.Width >= minimum && action.Height >= minimum, $"{action.Description} is {action.Width}x{action.Height}."));
        }
    }

    [SignedInAppUnderTestTheory]
    [InlineData(992)]
    [InlineData(1100)]
    public async Task TripsList_DateValues_AreNotClipped_AtTheOneRowFormWidths(int width)
    {
        var (context, page) = await OpenAsync(width, 900, "/trips");
        await using var _ = context;

        var fit = await page.EvaluateAsync<System.Text.Json.JsonElement>("""
            () => {
                const f = document.querySelector('#trip-date-from');
                f.value = '2027-12-28';
                const cs = getComputedStyle(f);
                const c = document.createElement('canvas').getContext('2d');
                c.font = cs.fontSize + ' ' + cs.fontFamily;
                const pad = parseFloat(cs.paddingLeft) + parseFloat(cs.paddingRight);
                return { client: f.clientWidth, needed: Math.round(c.measureText('12/28/2027').width + pad + 28), column: f.closest('.col-lg-2').getBoundingClientRect().width,
                         root: parseFloat(getComputedStyle(document.documentElement).fontSize) };
            }
            """);
        Assert.True(fit.GetProperty("client").GetDouble() >= fit.GetProperty("needed").GetDouble(), $"A date value needs {fit.GetProperty("needed")}px, the field is {fit.GetProperty("client")}px.");
        Assert.True(fit.GetProperty("column").GetDouble() >= 8.5 * fit.GetProperty("root").GetDouble() - 0.5, $"The date column is {fit.GetProperty("column")}px.");
        Assert.Equal(78, await page.Locator("form.trips-filter-card").EvaluateAsync<int>("e => Math.round(e.getBoundingClientRect().height)"));
    }

    [SignedInAppUnderTestFact]
    public async Task TripsList_SecondPage_ShowsThePagerInFull_AMarkedDisabledLink_AndTheSameRequests()
    {
        var (context, page) = await browsers.NewSignedInPageAsync(new ViewportScenario("flow", 1280, 900));
        await using var _ = context;
        var requests = new List<string>();
        page.Request += (_, request) =>
        {
            if (request.ResourceType is "document" or "fetch" or "xhr")
            {
                requests.Add(new Uri(request.Url).AbsolutePath);
            }
        };

        await page.GotoAsync(E2EEnvironment.Url("/trips?pageSize=2"));
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var pager = page.GetByRole(AriaRole.Navigation, new() { Name = "Trips pages" });
        await Assertions.Expect(pager).ToContainTextAsync(new Regex(@"Page 1 of [2-9]\d* \(\d+ trips\)"));
        Assert.Equal("dashed", await pager.GetByRole(AriaRole.Link, new() { Name = "Previous" }).EvaluateAsync<string>("e => getComputedStyle(e).borderTopStyle"));
        Assert.Equal("solid", await pager.GetByRole(AriaRole.Link, new() { Name = "Next" }).EvaluateAsync<string>("e => getComputedStyle(e).borderTopStyle"));

        Assert.All(requests, path => Assert.True(path is "/trips" or "/_blazor/initializers" or "/_blazor/negotiate", $"Unexpected request {path}."));
    }

    [SignedInAppUnderTestTheory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public async Task TripsList_DoesNotScrollSideways_InEveryState_AtPhoneWidthAndRaisedText(bool largeText, bool shared)
    {
        foreach (var state in new[] { string.Empty, $"q={new string('Q', 100)}", "from=not-a-date" })
        {
            var query = string.Join('&', new[] { shared ? "scope=shared" : null, state.Length == 0 ? null : state }.Where(part => part is not null));
            var (context, page) = await OpenAsync(320, 800, "/trips" + (query.Length == 0 ? string.Empty : "?" + query));
            await using var _ = context;
            if (largeText)
            {
                await TripSurfaceProbes.ScaleTextAsync(page);
            }

            var overflow = await TripSurfaceProbes.MeasureOverflowAsync(page);
            Assert.False(overflow.Overflows, $"/trips?{query} (largeText={largeText}): {overflow}");
        }
    }

    [SignedInDataFact]
    public async Task TripsList_SharedScope_ShowsItsEmptyState_AsARaisedSurfaceWithAnIcon()
    {
        var (context, page) = await OpenAsync(360, 800, "/trips?scope=shared");
        await using var _ = context;

        var state = page.Locator(".tp-list-state");
        if (await state.CountAsync() == 0)
        {
            throw new DataUnavailableException("The account has trips shared with it, so the Shared empty state does not render; the harness covers the state.");
        }

        await Assertions.Expect(state).ToHaveTextAsync("No trips have been shared with you yet.");
        await Assertions.Expect(state).ToHaveAttributeAsync("role", "status");
        var style = await state.EvaluateAsync<System.Text.Json.JsonElement>("e => { const s = getComputedStyle(e); return { radius: s.borderTopLeftRadius, border: s.borderTopWidth, padding: s.paddingTop, shadow: s.boxShadow, icon: !!e.querySelector(':scope > svg') }; }");
        Assert.Equal("12px", style.GetProperty("radius").GetString());
        Assert.Equal("1px", style.GetProperty("border").GetString());
        Assert.Equal("16px", style.GetProperty("padding").GetString());
        Assert.NotEqual("none", style.GetProperty("shadow").GetString());
        Assert.True(style.GetProperty("icon").GetBoolean());
    }

    [SignedInAppUnderTestTheory]
    [InlineData(360, 336, 780)]
    [InlineData(1280, 947.22, 955)]
    public async Task Dashboard_TripsRail_IsUnchanged(int width, double blockWidth, double blockHeight)
    {
        // The numbers are the T007 baseline of the measured account (feature 050 starting point), taken before any list-page rule existed.
        var (context, page) = await OpenAsync(width, 900, "/");
        await using var _ = context;

        var block = await page.Locator(".dash.dash-loaded").EvaluateAsync<System.Text.Json.JsonElement>("e => { const b = e.getBoundingClientRect(); return { w: b.width, h: b.height }; }");
        Assert.InRange(block.GetProperty("w").GetDouble(), blockWidth - 0.1, blockWidth + 0.1);
        Assert.InRange(block.GetProperty("h").GetDouble(), blockHeight - 0.5, blockHeight + 0.5);
        Assert.Equal(0, await page.Locator(".trips-grid, .trips-pager, .tp-list-state").CountAsync());
        var clamp = await page.Locator(".dash-rail-item .trip-card-name").First.EvaluateAsync<string>("e => getComputedStyle(e).webkitLineClamp");
        Assert.Equal("2", clamp);
    }

    // ===== Inbox drafts (US4) =====

    private sealed record DraftSurface(string Name, double Border, string Shadow, string Bg);

    private sealed record DraftGroupBox(string Id, double Top, double Bottom, int Cards, string Count, double HeadingSize, string HeadingFamily, double HeadingLeft, double? BulkRight, double? BulkHeight);

    private sealed record DraftCardBox(string Id, double Top, double Bottom, double Left, double Right, double Border, string Shadow, string Bg, double Radius, double BodyWidth,
        double DetailsBottom, double DetailsWidth, double ActionsTop, double ActionsLeft, double ActionsWidth, double Rem, IReadOnlyList<DraftButtonBox> Buttons, DraftSelectBox? Select);

    private sealed record DraftButtonBox(double H, double W, bool Disabled);

    private sealed record DraftSelectBox(double H, double Right);

    private sealed record DraftsMeasure(IReadOnlyList<DraftSurface> Chain, IReadOnlyList<DraftGroupBox> Groups, IReadOnlyList<DraftCardBox> Cards, string H1Family, double Rem, int ClientWidth);

    private async Task<(IBrowserContext Context, IPage Page)> OpenDraftsAsync(int width, string theme, bool largeText = false)
    {
        var (context, page) = await OpenAsync(width, 900, "/inbox/drafts", theme);
        if (await page.Locator(".draft-review-card").CountAsync() == 0)
        {
            await context.DisposeAsync();
            throw new DataUnavailableException("The account has no pending drafts; the harness covers the draft cards.");
        }

        if (largeText)
        {
            await TripSurfaceProbes.ScaleTextAsync(page);
        }

        return (context, page);
    }

    private static async Task<DraftsMeasure> MeasureDraftsAsync(IPage page)
    {
        var json = await page.EvaluateAsync<string>("""
            () => {
                const r = e => e.getBoundingClientRect();
                const cs = e => getComputedStyle(e);
                const frame = document.querySelector('.inbox-drafts-page > .card.tp-table-card');
                const chain = [
                    ['frame', frame],
                    ['header', frame.querySelector(':scope > .card-header')],
                    ['body', frame.querySelector(':scope > .card-body')],
                    ['toolbar', document.querySelector('[role="toolbar"][aria-label="Inbox draft actions"]')],
                    ...[...document.querySelectorAll('.draft-group')].map((g, i) => ['group' + i, g])
                ].map(([name, e]) => ({ name, border: parseFloat(cs(e).borderTopWidth), shadow: cs(e).boxShadow, bg: cs(e).backgroundColor }));
                const groups = [...document.querySelectorAll('.draft-group')].map(g => {
                    const h = g.querySelector('h2'), s = cs(h), bulk = g.querySelector('[data-testid="draft-bulk-add"]');
                    return { id: g.dataset.testid, top: r(g).top, bottom: r(g).bottom, cards: g.querySelectorAll('.draft-review-card').length,
                        count: h.querySelector('.badge').textContent.trim(), headingSize: parseFloat(s.fontSize), headingFamily: s.fontFamily, headingLeft: r(h).left,
                        bulkRight: bulk ? r(bulk).right : null, bulkHeight: bulk ? r(bulk).height : null };
                });
                const cards = [...document.querySelectorAll('.draft-review-card')].map(c => {
                    const s = cs(c), body = c.querySelector('.draft-review-body'), det = c.querySelector('.draft-review-details'), act = c.querySelector('.draft-review-actions'), sel = c.querySelector('select');
                    return { id: c.id, top: r(c).top, bottom: r(c).bottom, left: r(c).left, right: r(c).right, border: parseFloat(s.borderTopWidth), shadow: s.boxShadow, bg: s.backgroundColor,
                        radius: parseFloat(s.borderTopLeftRadius), bodyWidth: r(body).width, detailsBottom: r(det).bottom, detailsWidth: r(det).width,
                        actionsTop: r(act).top, actionsLeft: r(act).left, actionsWidth: r(act).width, rem: parseFloat(cs(document.documentElement).fontSize),
                        buttons: [...act.querySelectorAll('.btn')].map(b => ({ h: r(b).height, w: r(b).width, disabled: b.matches(':disabled') })),
                        select: sel ? { h: r(sel).height, right: r(sel).right } : null };
                });
                return JSON.stringify({ chain, groups, cards, h1Family: cs(document.querySelector('h1')).fontFamily, rem: parseFloat(cs(document.documentElement).fontSize), clientWidth: document.documentElement.clientWidth });
            }
            """);
        return System.Text.Json.JsonSerializer.Deserialize<DraftsMeasure>(json, WebJson)!;
    }


    [SignedInDataFact]
    public async Task InboxDrafts_TheDraftCardsAreTheOnlyRaisedSurfaces_AtEveryWidthInBothThemes()
    {
        foreach (var width in new[] { 320, 360, 576, 768, 1280 })
        {
            foreach (var theme in TripSurfaceProbes.Themes)
            {
                var (context, page) = await OpenDraftsAsync(width, theme);
                await using var _ = context;
                var measure = await MeasureDraftsAsync(page);

                foreach (var surface in measure.Chain)
                {
                    Assert.True(surface.Border == 0 && surface.Shadow == "none" && surface.Bg == "rgba(0, 0, 0, 0)",
                        $"{theme} {width}px: the {surface.Name} is a surface ({surface.Border}px border, {surface.Shadow}, {surface.Bg}).");
                }

                Assert.All(measure.Cards, card =>
                {
                    Assert.True(card.Border >= 1 && card.Shadow != "none" && card.Bg != "rgba(0, 0, 0, 0)", $"{theme} {width}px: a draft card is not raised.");
                    Assert.Equal(12, card.Radius);
                });
            }
        }
    }

    [SignedInDataFact]
    public async Task InboxDrafts_GroupsReadAsSections_HeadingInTheDisplayFace_CountEqualsCards_AndSpacingHolds()
    {
        foreach (var width in new[] { 320, 360, 1280 })
        {
            foreach (var theme in TripSurfaceProbes.Themes)
            {
                var (context, page) = await OpenDraftsAsync(width, theme);
                await using var _ = context;
                var measure = await MeasureDraftsAsync(page);

                Assert.NotEmpty(measure.Groups);
                foreach (var group in measure.Groups)
                {
                    Assert.True(group.HeadingSize >= 18, $"{group.Id} heading is {group.HeadingSize}px.");
                    Assert.Equal(measure.H1Family, group.HeadingFamily);
                    Assert.Equal(group.Cards.ToString(System.Globalization.CultureInfo.InvariantCulture), group.Count);
                    if (group.BulkRight is { } right)
                    {
                        // The heading and "Add N ready items" wrap together: nothing leaves the viewport at 320px.
                        Assert.True(right <= measure.ClientWidth + 0.5 && group.HeadingLeft >= 0, $"{group.Id} heading row leaves the viewport at {width}px.");
                        Assert.True(group.BulkHeight >= 44, $"The bulk button is {group.BulkHeight}px high.");
                    }
                }

                for (var index = 1; index < measure.Groups.Count; index++)
                {
                    Assert.True(measure.Groups[index].Top - measure.Groups[index - 1].Bottom >= 23.5, $"{theme} {width}px: groups are {measure.Groups[index].Top - measure.Groups[index - 1].Bottom}px apart.");
                }

                var ordered = measure.Cards.OrderBy(card => card.Top).ToList();
                for (var index = 1; index < ordered.Count; index++)
                {
                    Assert.True(ordered[index].Top - ordered[index - 1].Bottom >= 11.5, $"{theme} {width}px: draft cards touch.");
                }
            }
        }
    }

    [SignedInDataFact]
    public async Task InboxDrafts_ActionsAreTouchSized_FillTheCardBelow576px_AndSitBesideTheDetailsFrom576px()
    {
        foreach (var width in new[] { 320, 360, 576, 768, 1280 })
        {
            var (context, page) = await OpenDraftsAsync(width, "light");
            await using var _ = context;

            foreach (var card in (await MeasureDraftsAsync(page)).Cards)
            {
                Assert.Equal(3, card.Buttons.Count);
                Assert.All(card.Buttons, button => Assert.True(button.H >= 44, $"{card.Id} at {width}px has a {button.H}px high action."));
                if (width < 576)
                {
                    Assert.True(card.ActionsTop >= card.DetailsBottom - 1, $"{card.Id} actions sit beside the details at {width}px.");
                    Assert.All(card.Buttons, button => Assert.True(button.W >= card.BodyWidth - 1, $"{card.Id} has a {button.W}px action in a {card.BodyWidth}px card."));
                }
                else
                {
                    Assert.True(card.ActionsTop < card.DetailsBottom - 1, $"{card.Id} actions are beneath the details at {width}px.");
                    Assert.True(card.DetailsWidth >= 14 * card.Rem - 1, $"{card.Id} details are {card.DetailsWidth}px at {width}px.");
                }

                if (card.Select is { } select)
                {
                    Assert.True(select.Right <= card.Right + 0.5 && select.H >= 44, $"The leg select leaves or undersizes {card.Id} at {width}px.");
                }
            }
        }
    }

    [SignedInDataFact]
    public async Task InboxDrafts_DoesNotScrollSideways_AtPhoneWidthAndRaisedText()
    {
        foreach (var largeText in new[] { false, true })
        {
            var (context, page) = await OpenDraftsAsync(320, "light", largeText);
            await using var _ = context;

            var overflow = await TripSurfaceProbes.MeasureOverflowAsync(page);
            Assert.False(overflow.Overflows, $"/inbox/drafts (largeText={largeText}): {overflow}");
        }
    }

    [SignedInDataFact]
    public async Task InboxDrafts_StatusLinesAreTinted_FromTheTonePairs_InBothThemes()
    {
        foreach (var theme in TripSurfaceProbes.Themes)
        {
            var (context, page) = await OpenDraftsAsync(360, theme);
            await using var _ = context;

            var statuses = page.Locator(".draft-review-status");
            for (var index = 0; index < await statuses.CountAsync(); index++)
            {
                var status = statuses.Nth(index);
                var tone = await status.GetAttributeAsync("data-tone");
                var fill = await TripSurfaceProbes.ResolveColorAsync(page, $".draft-review-status[data-tone='{tone}']", "backgroundColor");
                var ink = await TripSurfaceProbes.ResolveColorAsync(page, $".draft-review-status[data-tone='{tone}']", "color");
                Assert.True(fill.A > 0, $"{theme}: the {tone} status line has no tint.");
                Assert.True(TripSurfaceProbes.Contrast(ink, fill) >= 4.5, $"{theme}: {tone} status is {TripSurfaceProbes.Contrast(ink, fill):0.00}:1.");
                Assert.NotEmpty((await status.InnerTextAsync()).Trim());
                Assert.Equal(1, await status.Locator("svg").CountAsync());
            }
        }
    }

    [SignedInDataFact]
    public async Task InboxDrafts_BehaviorIsUnchanged_RefreshBulkDialogDiscardDialogAndTheAddButtonsEnabledState()
    {
        var (context, page) = await OpenDraftsAsync(1280, "light");
        await using var _ = context;
        var cards = page.Locator(".draft-review-card");
        var before = await cards.CountAsync();

        // Refresh reloads the same drafts.
        await page.GetByRole(AriaRole.Button, new() { Name = "Refresh" }).ClickAsync();
        await Assertions.Expect(cards).ToHaveCountAsync(before);

        // The Add button is enabled only where the readiness says so; the Edit link points at the draft.
        foreach (var card in (await MeasureDraftsAsync(page)).Cards)
        {
            var locator = page.Locator($"#{card.Id}");
            var ready = await locator.GetAttributeAsync("data-readiness") == "ready";
            Assert.Equal(!ready, card.Buttons[0].Disabled);
            Assert.False(string.IsNullOrWhiteSpace(await locator.Locator(".draft-review-actions a.btn").GetAttributeAsync("href")));
        }

        // Add all ready items: the dialog lists the items, and Cancel leaves every draft where it was.
        var bulk = page.Locator("[data-testid='draft-bulk-add']");
        if (await bulk.CountAsync() > 0)
        {
            await bulk.ClickAsync();
            var summary = page.Locator("dialog[data-testid='draft-bulk-summary']");
            await Assertions.Expect(summary).ToBeVisibleAsync();
            await page.Locator("#draft-bulk-cancel").ClickAsync();
            await Assertions.Expect(summary).ToBeHiddenAsync();
        }

        // Discard asks first; Keep draft leaves the draft in the Inbox.
        await page.Locator(".draft-review-actions .btn-outline-danger").First.ClickAsync();
        await Assertions.Expect(page.Locator("dialog[data-testid='draft-discard-confirm']")).ToBeVisibleAsync();
        await page.Locator("#draft-discard-cancel").ClickAsync();
        await Assertions.Expect(cards).ToHaveCountAsync(before);
    }

    // ===== Favorites (US3) =====

    private const string FavoriteControls = "#favorite-search, #favorite-add, #favorite-delete-selected, .favorites-tabs .nav-link";

    private sealed record FavoriteRowMeasure(string Id, double Left, double Right, double Height, string Name, double NameHeight, double AddressHeight, double CheckWidth, double CheckHeight,
        bool Clipped, bool OutsideRow, IReadOnlyList<string> Cells);

    private static readonly System.Text.Json.JsonSerializerOptions WebJson = new(System.Text.Json.JsonSerializerDefaults.Web);

    private static async Task<IReadOnlyList<FavoriteRowMeasure>> MeasureFavoriteRowsAsync(IPage page)
    {
        var json = await page.EvaluateAsync<string>("""
            () => JSON.stringify([...document.querySelectorAll('.favorites-table tbody tr')].map(tr => {
                const r = e => e.getBoundingClientRect();
                const row = r(tr), name = tr.querySelector('th a'), address = tr.querySelector('td:nth-child(3) button'), check = tr.querySelector('.favorites-check');
                const cells = [...tr.children];
                return { id: name.dataset.testid.replace('favorite-edit-', ''), left: row.left, right: row.right, height: row.height, name: name.textContent.trim(),
                    nameHeight: r(name).height, addressHeight: r(address).height, checkWidth: r(check).width, checkHeight: r(check).height,
                    clipped: [name, address].some(e => e.scrollWidth > e.clientWidth + 1),
                    outsideRow: cells.some(c => c.textContent.trim().length > 0 && (r(c).right > row.right + 1 || r(c).left < row.left - 1 || r(c).width < 1)),
                    cells: cells.map(c => c.textContent.trim()) };
            }))
            """);
        return System.Text.Json.JsonSerializer.Deserialize<List<FavoriteRowMeasure>>(json, WebJson)!;
    }

    [SignedInDataFact]
    public async Task Favorites_ShowStackedCardsBelow768_AndARealTableFrom768_WithEveryValueVisible_AndTheRightTargetSizes()
    {
        await using var data = await ListPagesTestData.CreateFavoritesAsync(browsers);

        foreach (var width in new[] { 360, 768, 992, 1280 })
        {
            foreach (var theme in TripSurfaceProbes.Themes)
            {
                var (context, page) = await OpenAsync(width, 900, $"/favorites?q={data.Token}", theme);
                await using var _ = context;
                var stacked = width < 768;
                await Assertions.Expect(page.Locator(".favorites-table tbody tr")).ToHaveCountAsync(data.Favorites.Count);

                Assert.Equal(stacked ? "block" : "table", await page.Locator(".favorites-table").EvaluateAsync<string>("e => getComputedStyle(e).display"));
                if (!stacked)
                {
                    var columns = await page.Locator(".favorites-table thead th").EvaluateAllAsync<double[]>("els => els.map(e => e.getBoundingClientRect().left)");
                    Assert.Equal(5, columns.Distinct().Count());
                    Assert.Equal(columns.OrderBy(left => left), columns);
                }

                var rows = await MeasureFavoriteRowsAsync(page);
                foreach (var favorite in data.Favorites)
                {
                    var row = Assert.Single(rows, r => r.Id == favorite.Id.ToString());
                    Assert.Equal(favorite.Name, row.Name);
                    Assert.False(row.Clipped, $"{theme} {width}px: a value of '{favorite.Name.Length}' characters is clipped.");
                    Assert.False(row.OutsideRow, $"{theme} {width}px: a cell of '{favorite.Name.Length}' characters leaves its row.");
                }

                // Checkboxes: 44 by 44 on a phone, at least 24 by 24 from 768px.
                var minimum = await TripSurfaceProbes.TargetMinPxAsync(page);
                var floor = stacked ? minimum : 24;
                Assert.All(rows, row => Assert.True(row.CheckWidth >= floor && row.CheckHeight >= floor, $"{theme} {width}px: a checkbox label is {row.CheckWidth}x{row.CheckHeight}."));
                // Name link and address: 32px stacked, 24px (and rows about 50px) from 768px.
                var linkFloor = stacked ? 32 : 24;
                Assert.All(rows, row => Assert.True(row.NameHeight >= linkFloor && row.AddressHeight >= linkFloor, $"{theme} {width}px: link {row.NameHeight}px, address {row.AddressHeight}px."));
                if (!stacked)
                {
                    Assert.All(rows.Where(r => r.Cells[1].Length < 30), row => Assert.True(row.NameHeight < minimum, "From 768px the name link is a small inline link."));
                }

                var controls = await TripSurfaceProbes.MeasureTargetsAsync(page, FavoriteControls);
                Assert.True(controls.Count >= 5);
                Assert.All(controls, box => Assert.True(box.Height >= minimum, $"{theme} {width}px: {box.Description} is {box.Height}px high."));
            }
        }
    }

    [SignedInAppUnderTestFact]
    public async Task Favorites_SingleLineRows_AreAboutFiftyPixelsHigh_AtDesktopWidth_WithSmallInlineLinks()
    {
        var (context, page) = await OpenAsync(1280, 900, "/favorites");
        await using var _ = context;

        var rows = await MeasureFavoriteRowsAsync(page);
        Assert.True(rows.Count >= 5, "The account needs a few favorites for this case.");
        // Wrapped addresses make some rows taller; the shortest rows are the single-line ones.
        Assert.InRange(rows.Min(row => row.Height), 48, 56);
        Assert.All(rows, row => Assert.True(row.Height >= 48, $"A row is {row.Height}px high."));
        Assert.All(rows.Where(row => row.Height <= 56), row => Assert.True(row.NameHeight >= 24 && row.NameHeight < 44, $"The name link is {row.NameHeight}px high."));
        Assert.Equal("none", await page.Locator(".favorites-select-all-label").EvaluateAsync<string>("e => getComputedStyle(e).display"));
    }

    [SignedInAppUnderTestTheory]
    [InlineData(768)]
    [InlineData(800)]
    [InlineData(992)]
    [InlineData(1280)]
    public async Task Favorites_ToolbarIsStickyAtTheTop_FromTabletWidth_WithNoRowAboveIt_AndTheHamburgerStaysOnTop(int width)
    {
        var (context, page) = await OpenAsync(width, 700, "/favorites");
        await using var _ = context;

        var result = await page.EvaluateAsync<System.Text.Json.JsonElement>("""
            () => {
                window.scrollTo({ top: 1200, behavior: 'instant' });
                const bar = document.querySelector('.favorites-card > .card-header');
                const r = bar.getBoundingClientRect(), cs = getComputedStyle(bar);
                const probeAt = (x, y) => { const e = document.elementFromPoint(x, y); return e ? (e.closest('tr') ? 'row' : e.closest('.card-header') ? 'toolbar' : e.closest('.sidebar-toggle, button, a') ? 'chrome' : e.tagName) : null; };
                const toggle = document.querySelector('.sidebar-toggle');
                const t = toggle ? toggle.getBoundingClientRect() : null;
                const search = document.querySelector('#favorite-search').getBoundingClientRect();
                const card = document.querySelector('.favorites-card').getBoundingClientRect();
                const fixedLayers = [...document.querySelectorAll('*')].filter(e => getComputedStyle(e).position === 'fixed').map(e => parseInt(getComputedStyle(e).zIndex) || 0);
                return { position: cs.position, top: cs.top, z: parseInt(cs.zIndex), barTop: r.top, hits: [probeAt(r.left + 3, r.top + 3), probeAt(r.right - 3, r.top + 3), probeAt(r.left + r.width / 2, r.top + r.height - 2)],
                         hamburgerVisible: !!t && t.width > 0 && getComputedStyle(toggle).position === 'fixed', hamburger: t ? { l: t.left, r: t.right, t: t.top, b: t.bottom, topmost: document.elementFromPoint((t.left + t.right) / 2, (t.top + t.bottom) / 2) === toggle || toggle.contains(document.elementFromPoint((t.left + t.right) / 2, (t.top + t.bottom) / 2)) } : null,
                         searchInset: search.left - card.left, rem: parseFloat(getComputedStyle(document.documentElement).fontSize), scrollY: window.scrollY, maxFixedLayer: Math.max(0, ...fixedLayers) };
            }
            """);

        Assert.True(result.GetProperty("scrollY").GetDouble() > 0, "The 31 favorites did not scroll the page.");
        Assert.Equal("sticky", result.GetProperty("position").GetString());
        Assert.Equal("0px", result.GetProperty("top").GetString());
        Assert.Equal(900, result.GetProperty("z").GetInt32());
        Assert.InRange(result.GetProperty("barTop").GetDouble(), -0.5, 0.5);
        Assert.All(result.GetProperty("hits").EnumerateArray().Select(hit => hit.GetString()), hit => Assert.Equal("toolbar", hit));
        // Every fixed chrome layer paints above the toolbar.
        Assert.True(result.GetProperty("maxFixedLayer").GetInt32() > 900, "No fixed chrome layer is above the toolbar.");
        if (width < 992)
        {
            Assert.True(result.GetProperty("hamburgerVisible").GetBoolean(), "The hamburger is not shown at this width.");
            Assert.True(result.GetProperty("hamburger").GetProperty("topmost").GetBoolean(), "The hamburger is covered.");
            Assert.True(result.GetProperty("searchInset").GetDouble() >= 3.75 * result.GetProperty("rem").GetDouble() - 0.5, $"The search field starts {result.GetProperty("searchInset")}px from the card edge.");
            Assert.True(result.GetProperty("hamburger").GetProperty("r").GetDouble() <= result.GetProperty("searchInset").GetDouble() + 20, "The search field is too close to the hamburger.");
        }
    }

    [SignedInAppUnderTestFact]
    public async Task Favorites_ToolbarScrollsWithThePage_OnAPhone()
    {
        var (context, page) = await OpenAsync(360, 700, "/favorites");
        await using var _ = context;

        Assert.Equal("static", await page.Locator(".favorites-card > .card-header").EvaluateAsync<string>("e => getComputedStyle(e).position"));
        await page.EvaluateAsync("() => window.scrollTo({ top: 1200, behavior: 'instant' })");
        Assert.True(await page.Locator(".favorites-card > .card-header").EvaluateAsync<double>("e => e.getBoundingClientRect().bottom") < 0, "The toolbar stays on screen on a phone.");
    }

    [SignedInAppUnderTestTheory]
    [InlineData(768, false)]
    [InlineData(992, false)]
    [InlineData(1280, false)]
    [InlineData(768, true)]
    [InlineData(992, true)]
    [InlineData(1280, true)]
    public async Task Favorites_TableHasNoInnerScroll_AndThePageDoesNotScrollSideways_AtNormalAndRaisedText(int width, bool largeText)
    {
        var (context, page) = await OpenAsync(width, 900, "/favorites");
        await using var _ = context;
        if (largeText)
        {
            await TripSurfaceProbes.ScaleTextAsync(page);
        }

        var scroll = await page.Locator(".favorites-card .table-responsive").EvaluateAsync<System.Text.Json.JsonElement>("e => ({ client: e.clientWidth, scroll: e.scrollWidth })");
        Assert.True(scroll.GetProperty("scroll").GetInt32() <= scroll.GetProperty("client").GetInt32(), $"The table scrolls inside its card at {width}px (largeText={largeText}): {scroll}.");
        var overflow = await TripSurfaceProbes.MeasureOverflowAsync(page);
        Assert.False(overflow.Overflows, overflow.ToString());
    }

    [SignedInAppUnderTestTheory]
    [InlineData(320, false)]
    [InlineData(320, true)]
    [InlineData(360, false)]
    public async Task Favorites_DoesNotScrollSideways_OnAPhone_AtNormalAndRaisedText(int width, bool largeText)
    {
        var (context, page) = await OpenAsync(width, 800, "/favorites");
        await using var _ = context;
        if (largeText)
        {
            await TripSurfaceProbes.ScaleTextAsync(page);
        }

        var overflow = await TripSurfaceProbes.MeasureOverflowAsync(page);
        Assert.False(overflow.Overflows, overflow.ToString());
        Assert.Equal("block", await page.Locator(".favorites-table").EvaluateAsync<string>("e => getComputedStyle(e).display"));
        Assert.True(await page.Locator(".favorites-card .table-responsive").EvaluateAsync<bool>("e => e.scrollWidth <= e.clientWidth"));
    }

    [SignedInDataFact]
    public async Task Favorites_SelectingAndDeleting_StillWorks_FromTheStackedCard_AndTheNoticeDismisses()
    {
        await using var data = await ListPagesTestData.CreateFavoritesAsync(browsers);
        var (context, page) = await OpenAsync(360, 900, $"/favorites?q={data.Token}");
        await using var _ = context;

        // The visible "Select all" text toggles the header checkbox: the label wraps it.
        var selectAll = page.Locator("#favorite-select-all");
        await page.Locator(".favorites-select-all-label").ClickAsync();
        await Assertions.Expect(selectAll).ToBeCheckedAsync();
        await Assertions.Expect(page.Locator("#favorite-delete-selected")).ToContainTextAsync($"Delete ({data.Favorites.Count})");
        await page.Locator(".favorites-select-all-label").ClickAsync();
        await Assertions.Expect(selectAll).Not.ToBeCheckedAsync();
        await Assertions.Expect(page.Locator("#favorite-delete-selected")).ToBeDisabledAsync();

        // Two throwaway favorites are selected one by one, and only those two are deleted.
        var first = data.Normal!;
        var second = data.WebLink ?? data.LongName!;
        await page.Locator($"[data-testid='favorite-select-{first.Id}']").CheckAsync();
        await page.Locator($"[data-testid='favorite-select-{second.Id}']").CheckAsync();
        await Assertions.Expect(page.Locator(".favorites-table tbody tr.table-active")).ToHaveCountAsync(2);
        await Assertions.Expect(page.Locator("#favorite-delete-selected")).ToContainTextAsync("Delete (2)");
        await page.Locator("#favorite-delete-selected").ClickAsync();
        var dialog = page.Locator("dialog[data-testid='favorite-bulk-delete']");
        await Assertions.Expect(dialog).ToBeVisibleAsync();
        await Assertions.Expect(dialog).ToContainTextAsync("Remove 2 selected favorites?");
        await page.Locator("#favorite-bulk-delete-confirm").ClickAsync();
        await Assertions.Expect(dialog).ToBeHiddenAsync();

        var notice = page.Locator("[data-testid='favorite-save-message']");
        await Assertions.Expect(notice).ToHaveTextAsync("2 favorites removed");
        var dismiss = page.Locator("#favorite-save-message-close");
        var box = await dismiss.BoundingBoxAsync();
        Assert.True(box is { Width: >= 44, Height: >= 44 }, $"The notice dismiss button is {box?.Width}x{box?.Height}.");
        await dismiss.ClickAsync();
        await Assertions.Expect(notice).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator(".favorites-table tbody tr")).ToHaveCountAsync(data.Favorites.Count - 2);
    }

    [SignedInDataFact]
    public async Task Favorites_SelectionFromTheTable_ShowsTheCountAndTheSelectedRow()
    {
        await using var data = await ListPagesTestData.CreateFavoritesAsync(browsers);
        var (context, page) = await OpenAsync(1280, 900, $"/favorites?q={data.Token}");
        await using var _ = context;

        await Assertions.Expect(page.Locator(".favorites-select-all-label")).ToBeHiddenAsync();
        await page.Locator($"[data-testid='favorite-select-{data.Normal!.Id}']").CheckAsync();
        await Assertions.Expect(page.Locator("#favorite-delete-selected")).ToContainTextAsync("Delete (1)");
        await Assertions.Expect(page.Locator(".favorites-table tbody tr.table-active")).ToHaveCountAsync(1);
        await page.Locator("#favorite-select-all").CheckAsync();
        await Assertions.Expect(page.Locator(".favorites-table tbody tr.table-active")).ToHaveCountAsync(data.Favorites.Count);
        await page.Locator("#favorite-select-all").UncheckAsync();
        await Assertions.Expect(page.Locator("#favorite-delete-selected")).ToBeDisabledAsync();
    }

    [SignedInDataFact]
    public async Task Favorites_OpenAPlaceOnTheMap_FromTheStackedCardAndFromTheTable_KeepAndRemoveStillWork()
    {
        await using var data = await ListPagesTestData.CreateFavoritesAsync(browsers);

        foreach (var width in new[] { 360, 1280 })
        {
            var (context, page) = await OpenAsync(width, 900, $"/favorites?q={data.Token}");
            await using var _ = context;

            await page.Locator($"[data-testid='favorite-map-{data.Normal!.Id}']").ClickAsync();
            var map = page.Locator("dialog[data-testid='favorite-place-map']");
            await Assertions.Expect(map).ToBeVisibleAsync();
            await Assertions.Expect(map.Locator("#favorite-place-map-title")).ToHaveTextAsync(data.Normal.Name);

            // Remove asks first; Keep favorite there leaves the favorite in place.
            await page.Locator("#favorite-map-remove").ClickAsync();
            await Assertions.Expect(page.Locator("[data-testid='favorite-map-remove-warning']")).ToBeVisibleAsync();
            await page.Locator("#favorite-map-remove-cancel").ClickAsync();
            await Assertions.Expect(page.Locator("[data-testid='favorite-map-remove-warning']")).ToHaveCountAsync(0);
            await page.Locator("#favorite-map-keep").ClickAsync();
            await Assertions.Expect(map).ToBeHiddenAsync();
            await Assertions.Expect(page.Locator(".favorites-table tbody tr")).ToHaveCountAsync(data.Favorites.Count);
        }
    }

    [SignedInDataFact]
    public async Task Favorites_NewEditAndImport_OpenAsBefore_AndASearchWithNoMatchShowsItsState()
    {
        await using var data = await ListPagesTestData.CreateFavoritesAsync(browsers);
        var (context, page) = await OpenAsync(360, 900, $"/favorites?q={data.Token}");
        await using var _ = context;

        await page.Locator($"[data-testid='favorite-edit-{data.Normal!.Id}']").ClickAsync();
        await page.WaitForURLAsync(new Regex($"/favorites/{data.Normal.Id}", RegexOptions.IgnoreCase));
        await page.GoBackAsync();
        await page.Locator("#favorite-add").WaitForAsync();
        await page.Locator("#favorite-add").ClickAsync();
        await page.WaitForURLAsync(new Regex("/favorites/new"));
        await page.GoBackAsync();
        await page.Locator("#favorite-tab-import").ClickAsync();
        await page.WaitForURLAsync(new Regex("/favorites/import"));
        await page.GoBackAsync();

        var search = page.Locator("#favorite-search");
        await search.FillAsync($"zzz-{data.Token}-nothing");
        var state = page.Locator(".tp-list-state");
        await Assertions.Expect(state).ToHaveTextAsync("No favorites match your search.");
        await Assertions.Expect(state).ToHaveAttributeAsync("role", "status");
        Assert.Equal(1, await state.Locator(":scope > svg").CountAsync());
        Assert.Equal("1px", await state.EvaluateAsync<string>("e => getComputedStyle(e).borderTopWidth"));
        Assert.Equal("12px", await state.EvaluateAsync<string>("e => getComputedStyle(e).borderTopLeftRadius"));
        Assert.False((await TripSurfaceProbes.MeasureOverflowAsync(page)).Overflows);
    }

    [SignedInAppUnderTestTheory]
    [InlineData(320)]
    [InlineData(1280)]
    public async Task Favorites_HasNoSeriousOrCriticalAccessibilityViolations_InBothThemes(int width)
    {
        foreach (var theme in TripSurfaceProbes.Themes)
        {
            var (context, page) = await OpenAsync(width, 900, "/favorites", theme);
            await using var _ = context;

            var violations = await AccessibilityScanner.ScanPageAsync(page, $"Favorites [{theme}, {width}px]");
            Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
        }
    }

    // ===== Inbox history (US5) =====

    private async Task<(IBrowserContext Context, IPage Page)> OpenHistoryAsync(int width, string theme, bool largeText = false)
    {
        var (context, page) = await OpenAsync(width, 900, "/inbox/history", theme);
        if (await page.Locator(".inbox-history-table tbody tr").CountAsync() == 0)
        {
            await context.DisposeAsync();
            throw new DataUnavailableException("The account has no processed emails; the harness covers the history table.");
        }

        if (largeText)
        {
            await TripSurfaceProbes.ScaleTextAsync(page);
        }

        return (context, page);
    }

    [SignedInDataFact]
    public async Task InboxHistory_ShowsStackedCardsBelow768_AndARealTableFrom768_WithEveryValueVisible()
    {
        foreach (var width in new[] { 360, 768, 1280 })
        {
            foreach (var theme in TripSurfaceProbes.Themes)
            {
                var (context, page) = await OpenHistoryAsync(width, theme);
                await using var _ = context;

                var m = await page.EvaluateAsync<JsonElement>("""
                    () => {
                        const t = document.querySelector('.inbox-history-table');
                        const rows = [...t.querySelectorAll('tbody tr')];
                        const seen = c => { const b = c.getBoundingClientRect(); return b.width > 0 && b.height > 0; };
                        const first = rows[0];
                        return {
                            display: getComputedStyle(t).display, count: rows.length, cardRadius: getComputedStyle(first).borderTopLeftRadius,
                            missing: rows.flatMap(r => [...r.querySelectorAll('td')].slice(1, 4).filter(c => c.textContent.trim().length === 0 || !seen(c)).map(c => c.dataset.label)).length,
                            subjectFamily: getComputedStyle(first.querySelector('td')).fontFamily,
                            statusOk: rows.every(r => r.querySelector('.badge svg') && r.querySelector('.badge').textContent.trim().length > 0 && r.querySelector('.badge').getAttribute('aria-label')),
                            headerWidths: [...t.querySelectorAll('thead th')].map(h => h.getBoundingClientRect().width),
                            columns: [...t.querySelectorAll('thead th')].map(h => h.getBoundingClientRect().left)
                        };
                    }
                    """);
                Assert.Equal(0, m.GetProperty("missing").GetInt32());
                Assert.True(m.GetProperty("statusOk").GetBoolean(), $"{theme} {width}px: a status lacks its icon, word, or name.");
                if (width < 768)
                {
                    Assert.Equal("block", m.GetProperty("display").GetString());
                    Assert.Equal("12px", m.GetProperty("cardRadius").GetString());
                    Assert.Contains("Bricolage Grotesque", m.GetProperty("subjectFamily").GetString());
                    Assert.All(m.GetProperty("headerWidths").EnumerateArray(), w => Assert.True(w.GetDouble() <= 1.5, $"A column header is {w}px wide below 768px."));
                }
                else
                {
                    Assert.Equal("table", m.GetProperty("display").GetString());
                    var lefts = m.GetProperty("columns").EnumerateArray().Select(c => c.GetDouble()).ToList();
                    Assert.Equal(5, lefts.Count);
                    Assert.Equal(lefts.Distinct().OrderBy(left => left), lefts);
                }
            }
        }
    }

    [SignedInDataFact]
    public async Task InboxHistory_RowsAreAboutSeventyThreePixelsHigh_AtDesktopWidth_AndTheTableNeverScrollsInside()
    {
        foreach (var (width, largeText) in new[] { (768, false), (992, false), (1280, false), (768, true), (992, true), (1280, true) })
        {
            var (context, page) = await OpenHistoryAsync(width, "light", largeText);
            await using var _ = context;

            var scroll = await page.Locator(".inbox-history-page .table-responsive").EvaluateAsync<JsonElement>("e => ({ client: e.clientWidth, scroll: e.scrollWidth })");
            Assert.True(scroll.GetProperty("scroll").GetInt32() <= scroll.GetProperty("client").GetInt32(), $"The table scrolls inside its card at {width}px (largeText={largeText}): {scroll}.");
            var overflow = await TripSurfaceProbes.MeasureOverflowAsync(page);
            Assert.False(overflow.Overflows, overflow.ToString());

            if (width == 1280 && !largeText)
            {
                var heights = await page.Locator(".inbox-history-table tbody tr").EvaluateAllAsync<double[]>("rows => rows.map(r => r.getBoundingClientRect().height).sort((a, b) => a - b)");
                var median = heights[heights.Length / 2];
                Assert.InRange(median, 65, 81);
                Assert.True(heights[0] >= 56, $"The shortest row is {heights[0]}px.");
            }
        }
    }

    [SignedInAppUnderTestTheory]
    [InlineData(320, false)]
    [InlineData(320, true)]
    [InlineData(360, false)]
    public async Task InboxHistory_DoesNotScrollSideways_OnAPhone_AtNormalAndRaisedText(int width, bool largeText)
    {
        var (context, page) = await OpenAsync(width, 800, "/inbox/history");
        await using var _ = context;
        if (largeText)
        {
            await TripSurfaceProbes.ScaleTextAsync(page);
        }

        var overflow = await TripSurfaceProbes.MeasureOverflowAsync(page);
        Assert.False(overflow.Overflows, overflow.ToString());
        if (await page.Locator(".inbox-history-table").CountAsync() > 0)
        {
            Assert.Equal("block", await page.Locator(".inbox-history-table").EvaluateAsync<string>("e => getComputedStyle(e).display"));
            Assert.True(await page.Locator(".inbox-history-page .table-responsive").EvaluateAsync<bool>("e => e.scrollWidth <= e.clientWidth"));
        }
    }

    [SignedInDataFact]
    public async Task InboxHistory_ExposesOneTableWithFiveCellsPerRow_BelowTabletWidth()
    {
        var (context, page) = await OpenHistoryAsync(360, "light");
        await using var _ = context;

        var rows = await page.Locator(".inbox-history-table tbody tr").CountAsync();
        await Assertions.Expect(page.GetByRole(AriaRole.Table)).ToHaveCountAsync(1);
        await Assertions.Expect(page.GetByRole(AriaRole.Columnheader)).ToHaveCountAsync(5);
        await Assertions.Expect(page.GetByRole(AriaRole.Row)).ToHaveCountAsync(rows + 1);
        await Assertions.Expect(page.Locator(".inbox-history-table tbody").GetByRole(AriaRole.Cell)).ToHaveCountAsync(rows * 5);
    }

    [SignedInDataFact]
    public async Task InboxHistory_RefreshAndTheDraftsLink_BehaveAsBefore()
    {
        var (context, page) = await OpenHistoryAsync(1280, "light");
        await using var _ = context;

        var rows = await page.Locator(".inbox-history-table tbody tr").CountAsync();
        var refresh = page.Locator("button[title='Refresh inbox email history']");
        await refresh.ClickAsync();
        await Assertions.Expect(page.Locator(".inbox-history-table tbody tr")).ToHaveCountAsync(rows);
        await Assertions.Expect(refresh).ToBeEnabledAsync();

        var drafts = page.Locator("[aria-label='Inbox history actions'] a[href='/inbox/drafts']");
        await Assertions.Expect(drafts).ToHaveCountAsync(1);
        await drafts.ClickAsync();
        await page.WaitForURLAsync(new Regex("/inbox/drafts"));
        await page.GoBackAsync();
        await Assertions.Expect(page.Locator(".inbox-history-table")).ToBeVisibleAsync();
    }

    // ===== One family: header, spacing, bottom bar, controls (US6) =====

    private static readonly (string Name, string Path)[] ListPages =
    [
        ("Trips", "/trips"), ("Favorites", "/favorites"), ("Inbox drafts", "/inbox/drafts"), ("Inbox history", "/inbox/history")
    ];

    [SignedInAppUnderTestTheory]
    [InlineData(360)]
    [InlineData(1280)]
    public async Task ListPages_ShareOneHeader_AndTheSameGapBelowIt_InBothThemes(int width)
    {
        foreach (var theme in TripSurfaceProbes.Themes)
        {
            var gaps = new List<double>();
            foreach (var (name, path) in ListPages)
            {
                var (context, page) = await OpenAsync(width, 900, path, theme);
                await using var _ = context;

                var m = await page.EvaluateAsync<JsonElement>("""
                    () => {
                        const r = e => e.getBoundingClientRect();
                        const hdr = document.querySelector('header.entry-page-heading');
                        const tools = document.querySelector('.entry-page-tools');
                        const next = (tools ?? hdr).nextElementSibling;
                        return { h1: getComputedStyle(document.querySelector('h1')).fontSize, band: r(hdr).height, breadcrumb: !!hdr.querySelector('nav'),
                                 subtitle: !!document.querySelector('.entry-page-subtitle'), wrap: hdr.classList.contains('entry-page-heading-wrap'),
                                 gap: next ? r(next).top - r(tools ?? hdr).bottom : -1 };
                    }
                    """);
                Assert.Equal("18px", m.GetProperty("h1").GetString());
                Assert.True(m.GetProperty("band").GetDouble() >= 64, $"{name} [{theme} {width}px]: the header band is {m.GetProperty("band")}px.");
                Assert.InRange(m.GetProperty("band").GetDouble(), 63.5, 64.5); // the T007 baseline number
                Assert.True(m.GetProperty("breadcrumb").GetBoolean() && m.GetProperty("subtitle").GetBoolean(), $"{name} lost its breadcrumb or subtitle.");
                Assert.False(m.GetProperty("wrap").GetBoolean(), $"{name} passes WrapTitle.");
                gaps.Add(m.GetProperty("gap").GetDouble());
            }

            // The gap under the header comes from the shared header (20px, the T007 baseline) and is the same on all four pages.
            Assert.True(gaps.Max() - gaps.Min() < 0.5, $"[{theme} {width}px] the gap under the header differs: {string.Join(", ", gaps)}.");
            Assert.True(gaps[0] >= 16, $"[{theme} {width}px] the gap under the header is {gaps[0]}px, under --tp-space-4.");
        }
    }

    [SignedInAppUnderTestTheory]
    [InlineData(360, 780)]
    public async Task ListPages_LastBlockEndsAboveTheBottomBar_WithNoNewFixedOffset(int width, int height)
    {
        foreach (var (name, path) in ListPages)
        {
            var (context, page) = await OpenAsync(width, height, path);
            await using var _ = context;

            var gap = await page.EvaluateAsync<JsonElement>("""
                () => {
                    window.scrollTo({ top: document.documentElement.scrollHeight, behavior: 'instant' });
                    const bar = document.querySelector('#quick-nav');
                    const fixed = e => { for (let p = e; p && p !== document.documentElement; p = p.parentElement) if (getComputedStyle(p).position === 'fixed') return true; return false; };
                    const content = document.querySelector('.app-content') ?? document.querySelector('main');
                    const boxes = [...content.querySelectorAll('*')].filter(e => !fixed(e) && getComputedStyle(e).position !== 'absolute').map(e => e.getBoundingClientRect()).filter(b => b.width > 0 && b.height > 0);
                    return { bar: bar ? bar.getBoundingClientRect().top : null, lowest: Math.max(...boxes.map(b => b.bottom)), pad: getComputedStyle(content).paddingBottom };
                }
                """);
            Assert.NotEqual(JsonValueKind.Null, gap.GetProperty("bar").ValueKind);
            Assert.True(gap.GetProperty("lowest").GetDouble() <= gap.GetProperty("bar").GetDouble() + 0.5, $"{name}: the last element ends at {gap.GetProperty("lowest")}px, under the bottom bar at {gap.GetProperty("bar")}px.");
        }
    }

    [SignedInAppUnderTestTheory]
    [InlineData(800)]
    [InlineData(992)]
    public async Task ListPages_FitTheContentArea_WithTheSidebarExpandedRailOrDrawer(int width)
    {
        foreach (var (name, path) in ListPages)
        {
            var (context, page) = await OpenAsync(width, 900, path);
            await using var _ = context;

            var overflow = await TripSurfaceProbes.MeasureOverflowAsync(page);
            Assert.False(overflow.Overflows, $"{name} at {width}px: {overflow}");
            var inner = await page.Locator(".table-responsive").EvaluateAllAsync<string[]>("els => els.filter(e => e.scrollWidth > e.clientWidth).map(e => e.className)");
            Assert.Empty(inner);
        }
    }

    private static async Task<JsonElement> ReadControlAsync(IPage page, string selector) => await page.Locator(selector).First.EvaluateAsync<JsonElement>("""
        e => { const s = getComputedStyle(e), b = e.getBoundingClientRect();
               return { h: Math.round(b.height * 100) / 100, radius: s.borderTopLeftRadius, weight: s.fontWeight, size: s.fontSize, color: s.color, bg: s.backgroundColor, border: s.borderTopColor }; }
        """);

    private static void AssertSameControl(string kind, JsonElement a, JsonElement b, params string[] properties)
    {
        foreach (var property in properties)
        {
            Assert.True(a.GetProperty(property).ToString() == b.GetProperty(property).ToString(), $"{kind}: {property} is {a.GetProperty(property)} on one page and {b.GetProperty(property)} on the other.");
        }
    }

    [SignedInDataFact]
    public async Task ListPages_TheSameKindOfControl_HasTheSameShape_OnEveryPageThatHasIt()
    {
        foreach (var width in new[] { 1280, 360 })
        {
            foreach (var theme in TripSurfaceProbes.Themes)
            {
                var (draftsContext, drafts) = await OpenAsync(width, 900, "/inbox/drafts", theme);
                await using var _ = draftsContext;
                if (await drafts.Locator(".draft-review-card").CountAsync() == 0)
                {
                    throw new DataUnavailableException("The account has no pending drafts to compare controls with.");
                }

                var (historyContext, history) = await OpenAsync(width, 900, "/inbox/history", theme);
                await using var __ = historyContext;
                var (favoritesContext, favorites) = await OpenAsync(width, 900, "/favorites", theme);
                await using var ___ = favoritesContext;
                var (tripsContext, trips) = await OpenAsync(width, 900, "/trips", theme);
                await using var ____ = tripsContext;

                // Refresh (outline secondary icon button): Drafts and History are the same control; the Trips Apply icon button matches in shape and colors.
                var refreshDrafts = await ReadControlAsync(drafts, "[aria-label='Inbox draft actions'] .btn-outline-secondary");
                var refreshHistory = await ReadControlAsync(history, "[aria-label='Inbox history actions'] .btn-outline-secondary");
                AssertSameControl("Refresh", refreshDrafts, refreshHistory, "h", "radius", "weight", "size", "color", "bg", "border");
                AssertSameControl("Icon button", refreshHistory, await ReadControlAsync(trips, ".trips-filter-action[aria-label='Clear filters']"), "h", "radius", "weight", "color", "bg", "border");

                // The cross link between Drafts and History: the same shape (their outline colors are an existing, deliberate difference).
                AssertSameControl("Cross link", await ReadControlAsync(drafts, "[aria-label='Inbox draft actions'] a[href='/inbox/history']"), await ReadControlAsync(history, "[aria-label='Inbox history actions'] a[href='/inbox/drafts']"), "h", "radius", "weight", "size");

                // The filled primary button: Favorites New and the Drafts Add (an enabled one).
                var add = drafts.Locator(".draft-review-actions .btn-primary:not(:disabled)");
                if (await add.CountAsync() > 0)
                {
                    AssertSameControl("Filled primary", await ReadControlAsync(favorites, "#favorite-add"), await ReadControlAsync(drafts, ".draft-review-actions .btn-primary:not(:disabled)"), "h", "radius", "weight", "size", "color", "bg", "border");
                }

                // The outline danger button: Favorites Delete (disabled until a row is selected) and the Drafts Discard have the same shape.
                AssertSameControl("Outline danger", await ReadControlAsync(favorites, "#favorite-delete-selected"), await ReadControlAsync(drafts, ".draft-review-actions .btn-outline-danger"), "h", "radius", "weight", "size");

                // The count badge: the Favorites tab count and the Drafts group count.
                AssertSameControl("Count badge", await ReadControlAsync(favorites, "[data-testid='favorite-count-badge']"), await ReadControlAsync(drafts, ".draft-group h2 .badge"), "h", "radius", "weight", "size", "color", "bg");
            }
        }
    }

    // ===== Every condition: the overflow matrix (US7, SC-001) =====

    private static readonly (int Width, bool LargeText)[] MatrixViewports = [(320, false), (360, false), (768, false), (1280, false), (320, true)];

    private async Task AssertNoSidewaysScrollAsync(string path, string label)
    {
        foreach (var (width, largeText) in MatrixViewports)
        {
            foreach (var theme in TripSurfaceProbes.Themes)
            {
                var (context, page) = await OpenAsync(width, 900, path, theme);
                await using var _ = context;
                if (largeText)
                {
                    await TripSurfaceProbes.ScaleTextAsync(page);
                }

                var overflow = await TripSurfaceProbes.MeasureOverflowAsync(page);
                Assert.False(overflow.Overflows, $"{label} {path} [{theme}, {width}px, largeText={largeText}]: {overflow}");
                var inner = await page.Locator(".table-responsive").EvaluateAllAsync<string[]>("els => els.filter(e => e.scrollWidth > e.clientWidth).map(e => e.className)");
                Assert.True(inner.Length == 0, $"{label} {path} [{theme}, {width}px, largeText={largeText}]: a table scrolls inside its region.");
            }
        }
    }

    [SignedInAppUnderTestFact]
    public Task Matrix_TripsMine_Filled() => AssertNoSidewaysScrollAsync("/trips", "filled");

    [SignedInAppUnderTestFact]
    public Task Matrix_TripsShared_EmptyOrFilled() => AssertNoSidewaysScrollAsync("/trips?scope=shared", "shared");

    [SignedInAppUnderTestFact]
    public Task Matrix_TripsNoMatch_WithAnUnbrokenSearchTerm() => AssertNoSidewaysScrollAsync($"/trips?q={new string('Q', 100)}", "no match");

    [SignedInAppUnderTestFact]
    public Task Matrix_TripsInvalidFilter() => AssertNoSidewaysScrollAsync("/trips?from=not-a-date", "invalid filter");

    [SignedInAppUnderTestFact]
    public Task Matrix_FavoritesFilled() => AssertNoSidewaysScrollAsync("/favorites", "filled");

    [SignedInAppUnderTestFact]
    public Task Matrix_FavoritesNoMatch_WithAnUnbrokenSearchTerm() => AssertNoSidewaysScrollAsync($"/favorites?q={new string('Q', 100)}", "no match");

    [SignedInAppUnderTestFact]
    public Task Matrix_InboxDraftsFilled_OrEmpty() => AssertNoSidewaysScrollAsync("/inbox/drafts", "filled");

    [SignedInAppUnderTestFact]
    public Task Matrix_InboxHistoryFilled_OrEmpty() => AssertNoSidewaysScrollAsync("/inbox/history", "filled");

    [SignedInDataFact]
    public async Task Matrix_FavoritesWithLongTextData_FromTheTestDataHelper()
    {
        await using var data = await ListPagesTestData.CreateFavoritesAsync(browsers);
        await AssertNoSidewaysScrollAsync($"/favorites?q={data.Token}", "long text");
    }

    [SignedInDataFact]
    public async Task Matrix_TripsWithLongNames_FromTheTestDataHelper()
    {
        await using var data = ListPagesTestData.Create(browsers);
        await data.AddTripsWithLongNamesAsync();
        await AssertNoSidewaysScrollAsync($"/trips?q={data.Token}", "long text");
    }

    // ===== Every condition: the 20 axe combinations (US7, SC-007) =====

    [SignedInAppUnderTestTheory]
    [InlineData("/trips", 360)]
    [InlineData("/trips", 1280)]
    [InlineData("/trips?scope=shared", 360)]
    [InlineData("/trips?scope=shared", 1280)]
    [InlineData("/favorites", 360)]
    [InlineData("/favorites", 1280)]
    [InlineData("/inbox/drafts", 360)]
    [InlineData("/inbox/drafts", 1280)]
    [InlineData("/inbox/history", 360)]
    [InlineData("/inbox/history", 1280)]
    public async Task ListPages_HaveNoSeriousOrCriticalAccessibilityViolations_InBothThemes_AtPhoneAndDesktopWidth(string path, int width)
    {
        foreach (var theme in TripSurfaceProbes.Themes)
        {
            var (context, page) = await OpenAsync(width, 900, path, theme);
            await using var _ = context;

            var violations = await AccessibilityScanner.ScanPageAsync(page, $"{path} [{theme}, {width}px]");
            Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
        }
    }

    // ===== Behavior parity (US1, SC-011, SC-013) =====

    private static readonly string[] AllowedNonStatic = ["fetch /_blazor/initializers", "fetch /_blazor/negotiate?negotiateVersion=1"];

    [SignedInAppUnderTestTheory]
    [InlineData("/trips")]
    [InlineData("/favorites")]
    [InlineData("/inbox/drafts")]
    [InlineData("/inbox/history")]
    public async Task ListPages_MakeTheBaselineRequests_PlusTheOneNewStylesheet(string path)
    {
        var (context, page) = await OpenAsync(1280, 900, path);
        await using var _ = context;

        var entries = await page.EvaluateAsync<string[]>("() => performance.getEntriesByType('resource').map(e => e.initiatorType + ' ' + new URL(e.name).pathname + new URL(e.name).search)");
        // T007 baseline (resource timing, unchanged main code): 27 resources on each of the four pages, 24 of them files other than fonts, and only the two
        // Blazor circuit calls beyond static files. Fonts are left out of the count because a page that shows accented text fetches the latin-ext faces.
        var files = entries.Where(entry => !entry.Contains("/fonts/", StringComparison.Ordinal)).ToArray();
        Assert.Equal(25, files.Length);
        Assert.Single(files, entry => entry.EndsWith("/css/list-pages.css", StringComparison.Ordinal));
        Assert.Equal(AllowedNonStatic, entries.Where(entry => entry.StartsWith("fetch ", StringComparison.Ordinal) || entry.StartsWith("xmlhttprequest ", StringComparison.Ordinal)).ToArray());
    }

    [SignedInAppUnderTestFact]
    public async Task Trips_QueryValues_AfterSearchFilterScopeAndPaging_AreTheBaselineOnes()
    {
        var (context, page) = await OpenAsync(1280, 900, "/trips");
        await using var _ = context;
        var allowed = new[] { "q", "from", "to", "scope", "page", "pageSize" };
        void AssertKeys() => Assert.All(System.Web.HttpUtility.ParseQueryString(new Uri(page.Url).Query).AllKeys, key => Assert.Contains(key, allowed));

        await page.Locator("#trip-search").FillAsync("zzz-parity");
        await page.Locator("#trip-search").PressAsync("Enter");
        await page.WaitForURLAsync(new Regex(@"[?&]q=zzz-parity"));
        AssertKeys();

        await page.Locator("#trip-date-from").FillAsync("2026-01-01");
        await page.GetByRole(AriaRole.Button, new() { Name = "Apply trip filters" }).ClickAsync();
        await page.WaitForURLAsync(new Regex(@"[?&]from=2026-01-01"));
        AssertKeys();

        await page.Locator("[data-testid='trip-scope-switch'] a", new() { HasText = "Shared with me" }).ClickAsync();
        await page.WaitForURLAsync(new Regex(@"[?&]scope=shared"));
        AssertKeys();

        await page.GotoAsync(E2EEnvironment.Url("/trips?pageSize=2"));
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await page.GetByRole(AriaRole.Link, new() { Name = "Next" }).ClickAsync();
        await page.WaitForURLAsync(new Regex(@"[?&]page=2"));
        AssertKeys();
        Assert.Contains("pageSize=2", page.Url);
    }

    private const string PageLayoutSnapshot = """
        () => JSON.stringify([...document.querySelectorAll('main *, .app-content *')].map(e => {
            const b = e.getBoundingClientRect(), s = getComputedStyle(e);
            return [e.tagName, String(e.className).slice(0, 40), Math.round(b.width * 100) / 100, Math.round(b.height * 100) / 100, s.fontSize, s.backgroundColor, s.borderTopWidth, s.boxShadow].join('|');
        }))
        """;

    [SignedInAppUnderTestTheory]
    [InlineData("/", "Home")]
    [InlineData("/notifications", "Notifications")]
    [InlineData("TRIP", "")]
    public async Task OutOfScopePages_AreUnchanged_TheDashboardTheNotificationsPageAndTheTripPage(string path, string title)
    {
        var url = path == "TRIP" ? $"/trips/{E2EEnvironment.TripId:D}" : path;
        foreach (var width in new[] { 360, 1280 })
        {
            // T007 baseline: 18px and a 64px band on the dashboard and notifications; the trip page is 20px and 80px at 360 and 24px and 64px at 1280.
            var (h1Size, band) = path != "TRIP" ? ("18px", 64) : width == 360 ? ("20px", 80) : ("24px", 64);
            foreach (var theme in TripSurfaceProbes.Themes)
            {
                var (context, page) = await OpenAsync(width, 900, url, theme);
                await using var _ = context;
                await page.WaitForTimeoutAsync(800);

                if (title.Length > 0)
                {
                    await Assertions.Expect(page.Locator("h1").First).ToContainTextAsync(title);
                }

                Assert.Equal(h1Size, await page.Locator("h1").First.EvaluateAsync<string>("e => getComputedStyle(e).fontSize"));
                Assert.InRange(await page.Locator("header.entry-page-heading").First.EvaluateAsync<double>("e => e.getBoundingClientRect().height"), band - 0.5, band + 0.5);
                var overflow = await TripSurfaceProbes.MeasureOverflowAsync(page);
                Assert.False(overflow.Overflows, overflow.ToString());

                // Every box and paint on the page is the same with the new stylesheet taken out: nothing here is reached by it.
                var withSheet = await page.EvaluateAsync<string>(PageLayoutSnapshot);
                await page.EvaluateAsync("() => document.querySelectorAll('link[href*=\"list-pages.css\"]').forEach(link => { link.disabled = true; })");
                var withoutSheet = await page.EvaluateAsync<string>(PageLayoutSnapshot);
                Assert.Equal(withoutSheet, withSheet);
            }
        }
    }

    [SignedInAppUnderTestTheory]
    [InlineData("/trips")]
    [InlineData("/favorites")]
    [InlineData("/inbox/drafts")]
    [InlineData("/inbox/history")]
    public async Task ListPages_Print_HoldsTheSameComputedValuesWithoutTheNewStylesheet_AndTablesStayTables(string path)
    {
        foreach (var width in new[] { 360, 1280 })
        {
            var (context, page) = await OpenAsync(width, 900, path);
            await using var _ = context;
            await page.EmulateMediaAsync(new PageEmulateMediaOptions { Media = Media.Print });
            await page.WaitForTimeoutAsync(600); // let any color transition from the media switch finish before reading values

            var withSheet = await page.EvaluateAsync<string>(PageLayoutSnapshot);
            await page.EvaluateAsync("() => document.querySelectorAll('link[href*=\"list-pages.css\"]').forEach(link => { link.disabled = true; })");
            await page.WaitForTimeoutAsync(600);
            var withoutSheet = await page.EvaluateAsync<string>(PageLayoutSnapshot);
            Assert.Equal(withoutSheet, withSheet);

            Assert.Empty(await page.EvaluateAsync<string[]>("() => [...document.querySelectorAll('main tr')].filter(e => getComputedStyle(e).display !== 'table-row').map(e => e.className)"));
            Assert.Empty(await page.EvaluateAsync<string[]>("() => [...document.querySelectorAll('main .tp-list-state svg, main .favorites-select-all-label, main .inbox-history-table .badge svg')].filter(e => getComputedStyle(e).display !== 'none').map(e => e.tagName)"));
            Assert.Empty(await page.EvaluateAsync<string[]>("() => [...document.querySelectorAll('main *')].filter(e => getComputedStyle(e).position === 'sticky').map(e => e.tagName)"));
        }
    }
}
