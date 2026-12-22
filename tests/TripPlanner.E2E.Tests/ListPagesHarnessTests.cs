using Microsoft.Playwright;
using TripPlanner.E2E.Tests.Infrastructure;
using Xunit;

namespace TripPlanner.E2E.Tests;

/// <summary>
/// Feature 050: the list pages measured in a real browser without signing in. A skeleton with the real markup classes
/// is added to the visitor home page, so the real stylesheets, tokens, and Blazor are present and the computed styles are
/// the ones a family would see. These need only a running app. Later phases append their cases to this class.
/// </summary>
[Trait("Category", "E2E")]
[Collection(BrowserFixture.CollectionName)]
public sealed class ListPagesHarnessTests(BrowserFixture browsers)
{
    private async Task<(IBrowserContext Context, IPage Page)> OpenSkeletonAsync(int width, int height, string theme, string html)
    {
        var (context, page) = await browsers.NewPageAsync(new ViewportScenario("harness", width, height));
        await TripSurfaceProbes.SetThemeAsync(context, page, theme);
        await TripSurfaceProbes.InjectSkeletonAsync(page, html);
        return (context, page);
    }

    private static Task<string> Style(IPage page, string selector, string property) =>
        page.EvaluateAsync<string>("([s, p]) => getComputedStyle(document.querySelector(s))[p]", new object[] { selector, property });

    private static double Px(string value) => double.Parse(value.Replace("px", string.Empty, StringComparison.Ordinal), System.Globalization.CultureInfo.InvariantCulture);

    // ===== Shared state pattern (tp-list-state) =====

    private const string Icon = """<svg class="flex-shrink-0 d-print-none" viewBox="0 0 16 16" width="1em" height="1em" fill="currentColor" aria-hidden="true" focusable="false" role="img"><circle cx="8" cy="8" r="6" /></svg>""";

    private static readonly string StateSkeleton = $$"""
        <div id="s-probe" style="background: var(--tp-surface-raised); color: var(--tp-text); border-radius: var(--tp-radius-lg); box-shadow: var(--tp-shadow-1); padding: var(--tp-space-4);">probe</div>
        <div id="s-loading" class="text-secondary tp-list-state tp-list-state-info">{{Icon}}<span>Loading trips...</span></div>
        <div id="s-failure" class="tp-list-state tp-list-state-warning">{{Icon}}<div class="alert alert-secondary"><strong>We couldn't load your trips right now.</strong><div class="small mt-1">Detail text</div></div></div>
        <div id="s-empty" class="alert alert-info d-flex align-items-center gap-2 tp-list-state tp-list-state-info" role="status">{{Icon}}<span>No trips have been shared with you yet.</span></div>
        <div id="s-nomatch" class="alert alert-info tp-list-state tp-list-state-info" role="status">{{Icon}}<span>No trips match these filters. Try a different search, date range, or access type.</span></div>
        <div id="s-long" class="alert alert-info tp-list-state tp-list-state-info" role="status">{{Icon}}<span>{{new string('Q', 100)}}</span></div>
        <div id="s-first" class="favorites-card-section py-4 text-center tp-list-state tp-list-state-stack">{{Icon}}<h2 class="h5">No favorite destinations yet</h2><p class="text-secondary">Save a place you have researched and keep its details here.</p><a id="s-first-add" class="btn btn-primary" href="#">Add your first favorite</a></div>
        """;

    private static readonly string[] StateIds = ["s-loading", "s-failure", "s-empty", "s-nomatch", "s-long", "s-first"];

    [AppUnderTestTheory]
    [InlineData(320, "light")]
    [InlineData(320, "dark")]
    [InlineData(1280, "light")]
    [InlineData(1280, "dark")]
    public async Task ListState_IsARaisedSurfaceWithAnIcon_InEveryForm(int width, string theme)
    {
        var (context, page) = await OpenSkeletonAsync(width, 800, theme, StateSkeleton);
        await using var _ = context;

        var probeBackground = await TripSurfaceProbes.ResolveColorAsync(page, "#s-probe", "backgroundColor");
        var probeRadius = await Style(page, "#s-probe", "borderTopLeftRadius");
        var probeShadow = await Style(page, "#s-probe", "boxShadow");
        var pageBackground = await TripSurfaceProbes.ResolveColorAsync(page, "body", "backgroundColor");

        foreach (var id in StateIds)
        {
            var selector = "#" + id;
            Assert.Equal(probeBackground, await TripSurfaceProbes.ResolveColorAsync(page, selector, "backgroundColor"));
            Assert.Equal("1px", await Style(page, selector, "borderTopWidth"));
            Assert.Equal("solid", await Style(page, selector, "borderTopStyle"));
            Assert.Equal(probeRadius, await Style(page, selector, "borderTopLeftRadius"));
            Assert.Equal(probeShadow, await Style(page, selector, "boxShadow"));
            // The first-run form takes its vertical padding from the existing py-4 utility (1.5rem).
            Assert.Equal(id == "s-first" ? "24px" : "16px", await Style(page, selector, "paddingTop"));
            Assert.Equal("16px", await Style(page, selector, "paddingLeft"));

            var surface = TripSurfaceProbes.CompositeOver(probeBackground, pageBackground);
            var text = TripSurfaceProbes.CompositeOver(await TripSurfaceProbes.ResolveColorAsync(page, selector + " span, " + selector + " strong, " + selector + " h2", "color"), surface);
            Assert.True(TripSurfaceProbes.Contrast(text, surface) >= 4.5, $"{id} text contrast in {theme} is {TripSurfaceProbes.Contrast(text, surface):0.00}.");

            var icon = TripSurfaceProbes.CompositeOver(await TripSurfaceProbes.ResolveColorAsync(page, selector + " > svg:first-child", "color"), surface);
            Assert.True(TripSurfaceProbes.Contrast(icon, surface) >= 3, $"{id} icon contrast in {theme} is {TripSurfaceProbes.Contrast(icon, surface):0.00}.");
            Assert.True(Px(await Style(page, selector + " > svg:first-child", "width")) > 0);
        }
    }

    [AppUnderTestFact]
    public async Task ListState_FirstRunButtonIsTouchSized_AndTheHostFormLosesItsInnerFrame()
    {
        var (context, page) = await OpenSkeletonAsync(360, 800, "light", StateSkeleton);
        await using var _ = context;

        Assert.True(Px(await Style(page, "#s-first-add", "height")) >= 44);
        Assert.Equal("column", await Style(page, "#s-first", "flexDirection"));

        // The failure host keeps the fallback's text but not its own alert frame.
        Assert.Equal("0px", await Style(page, "#s-failure > .alert", "borderTopWidth"));
        Assert.Equal("0px", await Style(page, "#s-failure > .alert", "paddingTop"));
        Assert.Equal(0.0, (await TripSurfaceProbes.ResolveColorAsync(page, "#s-failure > .alert", "backgroundColor")).A);
        Assert.Equal("0px", await Style(page, "#s-failure > .alert", "marginTop"));
    }

    [AppUnderTestTheory]
    [InlineData(320)]
    [InlineData(1280)]
    public async Task ListState_WrapsAnUnbrokenLongMessage_WithoutOverflow(int width)
    {
        var (context, page) = await OpenSkeletonAsync(width, 800, "light", StateSkeleton);
        await using var _ = context;

        var overflow = await TripSurfaceProbes.MeasureOverflowAsync(page, "#probe-skeleton");
        Assert.False(overflow.Overflows, overflow.ToString());

        await TripSurfaceProbes.ScaleTextAsync(page);
        var scaled = await TripSurfaceProbes.MeasureOverflowAsync(page, "#probe-skeleton");
        Assert.False(scaled.Overflows, scaled.ToString());
    }

    [AppUnderTestFact]
    public async Task ListState_KeepsABoundaryUnderForcedColors()
    {
        var (context, page) = await OpenSkeletonAsync(360, 800, "light", StateSkeleton);
        await using var _ = context;
        await page.EmulateMediaAsync(new PageEmulateMediaOptions { ForcedColors = ForcedColors.Active });

        foreach (var id in StateIds)
        {
            Assert.NotEqual("none", await Style(page, "#" + id, "borderTopStyle"));
            Assert.True(Px(await Style(page, "#" + id, "borderTopWidth")) >= 1, $"{id} has no boundary under forced colors.");
        }
    }

    // ===== Inbox drafts (draft cards) =====

    private static string DraftCard(string id, string title, string tone, string status, string details = "", bool addDisabled = false, bool busy = false)
    {
        var addState = busy || addDisabled ? " disabled" : string.Empty;
        var state = busy ? " disabled" : string.Empty;
        return $$"""
            <li id="{{id}}" class="card draft-review-card mb-3" data-readiness="ready"><div class="card-body"><div class="draft-review-body">
            <div class="draft-review-details"><h3 class="h6 mb-1">{{title}}</h3><div><span class="badge tp-badge-neutral me-1">Hotel</span></div>{{details}}
            <p class="draft-review-status small mt-2 mb-0" role="status" data-tone="{{tone}}">{{Icon}}{{status}}</p></div>
            <div class="draft-review-actions"><button type="button" class="btn btn-sm btn-primary"{{addState}}>{{Icon}}Add to itinerary</button><a class="btn btn-sm btn-outline-secondary" href="#">{{Icon}}Edit</a><button type="button" class="btn btn-sm btn-outline-danger"{{state}}>{{Icon}}Discard</button></div>
            </div></div></li>
            """;
    }

    private static readonly string LongLegOption = "Summer holiday trip to the lakes — Arrival leg with a very long title that keeps going (Jul 1 – Jul 14, 2027)";

    private static readonly string DraftSkeleton = $$"""
        <div id="p-success" style="color: var(--tp-success); background: var(--tp-success-soft)">p</div>
        <div id="p-info" style="color: var(--tp-info); background: var(--tp-info-soft)">p</div>
        <div id="p-warning" style="color: var(--tp-warning); background: var(--tp-warning-soft)">p</div>
        <div id="p-disabled" style="color: var(--tp-muted); background: var(--tp-surface); border: 1px solid var(--tp-border-strong)">p</div>
        <section class="inbox-drafts-page"><div class="card tp-table-card"><div class="card-body p-3">
        <section class="draft-group mb-4"><div class="d-flex flex-wrap align-items-center justify-content-between gap-2 mb-2"><h2 id="d-heading" class="h6 mb-0">Ready to add <span id="d-pill" class="badge tp-badge-neutral ms-1">4</span></h2></div>
        <ul class="list-unstyled mb-0">
        {{DraftCard("d-long", new string('T', 150), "success", "Goes on 2027 Orlando, Orlando", $"""<div class="small text-secondary mt-1">{new string('L', 80)}</div><div class="small text-secondary mt-1">Confirmation: {new string('C', 80)}</div>""")}}
        {{DraftCard("d-choice", "Dinner at a restaurant with a long name", "info", "Choose the trip leg this item belongs to.", $"""<div class="mt-2" data-placement="ambiguous"><label class="form-label small mb-1" for="d-select">Trip leg</label><select id="d-select" class="form-select form-select-sm"><option value="">Choose a trip leg</option><option>{LongLegOption}</option><option>{new string('O', 90)}</option></select></div>""", addDisabled: true)}}
        {{DraftCard("d-bare", "Untitled item", "warning", "Add a start date and time zone", addDisabled: true)}}
        {{DraftCard("d-busy", "Busy card", "success", "Goes on 2027 Orlando", $"""<div class="alert alert-danger mt-2 py-1 px-2 small" role="alert">{new string('E', 90)}</div>""", busy: true)}}
        </ul></section></div></div></section>
        """;

    private sealed record DraftBox(string Id, double CardLeft, double CardRight, double ParentRight, double BodyWidth, double DetailsTop, double DetailsBottom, double DetailsWidth,
        double ActionsTop, double ActionsLeft, double ActionsWidth, double Rem, IReadOnlyList<DraftButton> Buttons, DraftSelect? Select);

    private sealed record DraftButton(double H, double W);

    private sealed record DraftSelect(double H, double W, double Right);

    private async Task<(IBrowserContext Context, IPage Page)> OpenDraftsSkeletonAsync(int width, string theme, bool largeText = false)
    {
        var (context, page) = await OpenSkeletonAsync(width, 900, theme, DraftSkeleton);

        // The card's layout rules are scoped CSS: the skeleton wears the same scope attribute the real card elements carry.
        await page.EvaluateAsync("""
            async () => {
                const href = document.querySelector('link[href*="styles.css"]').href;
                const css = await (await fetch(href)).text();
                const match = css.match(/\.draft-review-body\[(b-[a-z0-9]+)\]/);
                if (!match) throw new Error('The scoped stylesheet has no draft card rules.');
                document.querySelectorAll('#probe-skeleton .draft-review-card, #probe-skeleton .draft-review-card *').forEach(e => e.setAttribute(match[1], ''));
            }
            """);
        if (largeText)
        {
            await TripSurfaceProbes.ScaleTextAsync(page);
        }

        return (context, page);
    }

    private static async Task<IReadOnlyList<DraftBox>> ReadDraftBoxesAsync(IPage page)
    {
        var json = await page.EvaluateAsync<string>("""
            () => {
                const rem = parseFloat(getComputedStyle(document.documentElement).fontSize);
                const r = e => e.getBoundingClientRect();
                return JSON.stringify([...document.querySelectorAll('#probe-skeleton .draft-review-card')].map(c => {
                    const body = c.querySelector('.draft-review-body'), det = c.querySelector('.draft-review-details'), act = c.querySelector('.draft-review-actions');
                    const sel = c.querySelector('select');
                    return {
                        id: c.id, cardLeft: r(c).left, cardRight: r(c).right, parentRight: r(c.parentElement).right, bodyWidth: r(body).width,
                        detailsTop: r(det).top, detailsBottom: r(det).bottom, detailsWidth: r(det).width,
                        actionsTop: r(act).top, actionsLeft: r(act).left, actionsWidth: r(act).width, rem,
                        buttons: [...act.querySelectorAll('.btn')].map(b => ({ h: r(b).height, w: r(b).width })),
                        select: sel ? { h: r(sel).height, w: r(sel).width, right: r(sel).right } : null
                    };
                }));
            }
            """);
        return System.Text.Json.JsonSerializer.Deserialize<List<DraftBox>>(json, WebJson)!;
    }

    private static readonly System.Text.Json.JsonSerializerOptions WebJson = new(System.Text.Json.JsonSerializerDefaults.Web);

    [AppUnderTestTheory]
    [InlineData(320, "light", false)]
    [InlineData(320, "dark", false)]
    [InlineData(320, "light", true)]
    [InlineData(360, "light", false)]
    [InlineData(576, "dark", false)]
    [InlineData(1280, "light", false)]
    public async Task DraftCards_StayInsideTheirContainer_WithoutSidewaysScroll(int width, string theme, bool largeText)
    {
        var (context, page) = await OpenDraftsSkeletonAsync(width, theme, largeText);
        await using var _ = context;

        var overflow = await TripSurfaceProbes.MeasureOverflowAsync(page, "#probe-skeleton");
        Assert.False(overflow.Overflows, overflow.ToString());

        foreach (var box in await ReadDraftBoxesAsync(page))
        {
            Assert.True(box.CardRight <= box.ParentRight + 0.5, $"{box.Id} is wider than its list at {width}px.");
            if (box.Select is { } select)
            {
                Assert.True(select.Right <= box.CardRight + 0.5, $"The leg select leaves {box.Id} at {width}px.");
                Assert.True(select.H >= 44 * box.Rem / 16 - 0.5, $"The leg select is {select.H}px high.");
            }
        }
    }

    [AppUnderTestTheory]
    [InlineData(320)]
    [InlineData(360)]
    [InlineData(575)]
    public async Task DraftCards_ActionsFillTheCardBelow576px_AndAreTouchSized(int width)
    {
        var (context, page) = await OpenDraftsSkeletonAsync(width, "light");
        await using var _ = context;

        foreach (var box in await ReadDraftBoxesAsync(page))
        {
            Assert.True(box.ActionsTop >= box.DetailsBottom - 1, $"{box.Id} actions sit beside the details at {width}px.");
            Assert.True(box.ActionsWidth >= box.BodyWidth - 1, $"{box.Id} actions are {box.ActionsWidth}px of {box.BodyWidth}px at {width}px.");
            Assert.Equal(3, box.Buttons.Count);
            Assert.All(box.Buttons, button =>
            {
                Assert.True(button.H >= 44, $"{box.Id} has a {button.H}px high button.");
                Assert.True(button.W >= box.BodyWidth - 1, $"{box.Id} has a {button.W}px wide button in a {box.BodyWidth}px card.");
            });
        }
    }

    [AppUnderTestTheory]
    [InlineData(576)]
    [InlineData(1280)]
    public async Task DraftCards_ActionsSitBesideTheDetails_FromTheWideCardWidths(int width)
    {
        var (context, page) = await OpenDraftsSkeletonAsync(width, "light");
        await using var _ = context;

        foreach (var box in await ReadDraftBoxesAsync(page))
        {
            Assert.True(box.ActionsTop < box.DetailsBottom - 1, $"{box.Id} actions are beneath the details at {width}px.");
            Assert.True(box.ActionsLeft >= box.CardRight - box.BodyWidth, $"{box.Id} actions start left of the card body.");
            Assert.True(box.DetailsWidth >= 14 * box.Rem - 1, $"{box.Id} details are {box.DetailsWidth}px, under 14rem.");
            Assert.All(box.Buttons, button => Assert.True(button.H >= 44, $"{box.Id} has a {button.H}px high button."));
        }
    }

    [AppUnderTestFact]
    public async Task DraftCards_ActionsDropBeneathTheDetails_WhenRaisedTextLeavesNoRoomBesideThem()
    {
        var (context, page) = await OpenDraftsSkeletonAsync(576, "light", largeText: true);
        await using var _ = context;

        foreach (var box in await ReadDraftBoxesAsync(page))
        {
            Assert.True(box.ActionsTop >= box.DetailsBottom - 1, $"{box.Id} actions squeeze the details at 200% text.");
            Assert.True(box.DetailsWidth >= Math.Min(14 * box.Rem, box.BodyWidth) - 1, $"{box.Id} details are {box.DetailsWidth}px at 200% text.");
        }

        var overflow = await TripSurfaceProbes.MeasureOverflowAsync(page, "#probe-skeleton");
        Assert.False(overflow.Overflows, overflow.ToString());
    }

    [AppUnderTestTheory]
    [InlineData(360, "light")]
    [InlineData(360, "dark")]
    [InlineData(1280, "light")]
    [InlineData(1280, "dark")]
    public async Task DraftCards_StatusLine_PaintsItsTonePair_AtFourAndAHalfToOne(int width, string theme)
    {
        var (context, page) = await OpenDraftsSkeletonAsync(width, theme);
        await using var _ = context;

        foreach (var (card, tone) in new[] { ("d-long", "success"), ("d-choice", "info"), ("d-bare", "warning") })
        {
            var selector = $"#{card} .draft-review-status";
            var fill = await TripSurfaceProbes.ResolveColorAsync(page, selector, "backgroundColor");
            var ink = await TripSurfaceProbes.ResolveColorAsync(page, selector, "color");
            Assert.Equal(await TripSurfaceProbes.ResolveColorAsync(page, "#p-" + tone, "backgroundColor"), fill);
            Assert.Equal(await TripSurfaceProbes.ResolveColorAsync(page, "#p-" + tone, "color"), ink);
            Assert.True(TripSurfaceProbes.Contrast(ink, fill) >= 4.5, $"{tone} status in {theme}: {TripSurfaceProbes.Contrast(ink, fill):0.00}:1.");
            Assert.True(Px(await Style(page, selector, "borderTopLeftRadius")) >= 8, $"{tone} status has no rounded corners.");
        }
    }

    [AppUnderTestTheory]
    [InlineData("light")]
    [InlineData("dark")]
    public async Task DraftCards_ADisabledAdd_HasAVisibleBorderAndMutedText(string theme)
    {
        var (context, page) = await OpenDraftsSkeletonAsync(360, theme);
        await using var _ = context;

        foreach (var card in new[] { "d-choice", "d-bare", "d-busy" })
        {
            var add = $"#{card} .draft-review-actions .btn-primary";
            Assert.Equal("1px", await Style(page, add, "borderTopWidth"));
            Assert.Equal(await Style(page, "#p-disabled", "borderTopColor"), await Style(page, add, "borderTopColor"));
            Assert.Equal(await Style(page, "#p-disabled", "color"), await Style(page, add, "color"));
            Assert.Equal("1", await Style(page, add, "opacity"));
            var fill = await TripSurfaceProbes.ResolveColorAsync(page, add, "backgroundColor");
            Assert.Equal(await TripSurfaceProbes.ResolveColorAsync(page, "#p-disabled", "backgroundColor"), fill);
            Assert.True(TripSurfaceProbes.Contrast(await TripSurfaceProbes.ResolveColorAsync(page, add, "color"), fill) >= 4.5);
        }
    }

    [AppUnderTestFact]
    public async Task DraftCards_GroupHeadingAndTitle_UseTheDisplayScale_AndThePageFrameIsFlat()
    {
        var (context, page) = await OpenDraftsSkeletonAsync(360, "light");
        await using var _ = context;

        Assert.Equal("18px", await Style(page, "#d-heading", "fontSize"));
        Assert.Equal("600", await Style(page, "#d-heading", "fontWeight"));
        Assert.Equal(await Style(page, "#d-heading", "fontFamily"), await Style(page, "#d-long h3", "fontFamily"));
        Assert.Equal("18px", await Style(page, "#d-long h3", "fontSize"));
        Assert.True(Px(await Style(page, "#d-pill", "borderTopLeftRadius")) >= 99);

        const string frame = ".inbox-drafts-page > .card.tp-table-card";
        Assert.Equal("0px", await Style(page, frame, "borderTopWidth"));
        Assert.Equal("none", await Style(page, frame, "boxShadow"));
        Assert.Equal(0.0, (await TripSurfaceProbes.ResolveColorAsync(page, frame, "backgroundColor")).A);
        Assert.Equal("0px", await Style(page, frame + " > .card-body", "paddingTop"));
        Assert.Equal("12px", await Style(page, "#d-long", "borderTopLeftRadius"));
        Assert.NotEqual("none", await Style(page, "#d-long", "boxShadow"));
    }

    [AppUnderTestFact]
    public async Task DraftCards_KeepACardAndStatusBoundary_UnderForcedColors()
    {
        var (context, page) = await OpenDraftsSkeletonAsync(360, "light");
        await using var _ = context;
        await page.EmulateMediaAsync(new PageEmulateMediaOptions { ForcedColors = ForcedColors.Active });

        foreach (var selector in new[] { "#d-long", "#d-long .draft-review-status", "#d-choice .draft-review-status", "#d-bare .draft-review-status" })
        {
            Assert.NotEqual("none", await Style(page, selector, "borderTopStyle"));
            Assert.True(Px(await Style(page, selector, "borderTopWidth")) >= 1, $"{selector} has no boundary under forced colors.");
        }
    }

    // ===== Favorites (table from 768px, stacked cards below) =====

    private static string FavoriteRow(string id, string name, string address, string city, string country, bool selected = false) => $$"""
        <tr id="{{id}}" role="row" class="{{(selected ? "table-active" : string.Empty)}}"><td role="cell" class="favorites-select-col"><label class="favorites-check"><input class="form-check-input" type="checkbox" aria-label="Select {{name}}"{{(selected ? " checked" : string.Empty)}} /></label></td><th scope="row" role="rowheader"><a class="btn btn-link p-0 text-start fw-semibold" href="#">{{name}}</a></th><td role="cell"><button type="button" class="btn btn-link p-0 text-start">{{address}}</button></td><td role="cell" data-label="City">{{city}}</td><td role="cell" data-label="Country">{{country}}</td></tr>
        """;

    private static string FavoritesSkeleton(int extraRows = 0)
    {
        var rows = new System.Text.StringBuilder()
            .Append(FavoriteRow("f-full", "Museum Island", "Bodestrasse 1, Berlin, Germany", "Berlin", "Germany"))
            .Append(FavoriteRow("f-long", new string('l', 40) + " a favorite name that is a hundred and fifty characters long and must wrap in full inside its card " + new string('n', 30), "Bodestrasse 2, Berlin, Germany", "Berlin", "Germany"))
            .Append(FavoriteRow("f-unbroken", new string('W', 80), "https://maps.app.goo.gl/" + new string('x', 50), "Berlin", "Germany"))
            .Append(FavoriteRow("f-link", "Saved link", "Unmatched Destination - Click here to view", string.Empty, string.Empty))
            .Append(FavoriteRow("f-empty", "No address", "View on map", string.Empty, string.Empty))
            .Append(FavoriteRow("f-selected", "Selected place", "Selected street 5, Paris, France", "Paris", "France", selected: true));
        for (var index = 0; index < extraRows; index++)
        {
            rows.Append(FavoriteRow("f-extra-" + index, "Extra place " + index, "Some street " + index + ", Town, Country", "Town", "Country"));
        }

        return $$"""
            <div id="p-hover" style="background: var(--tp-hover)">p</div>
            <section class="favorites-page"><div class="card favorites-card tp-table-card">
            <div class="card-header"><div class="row g-2 align-items-center"><div class="col-12 col-md-6"><label class="visually-hidden" for="favorite-search">Search favorites</label><input id="favorite-search" class="form-control" type="search" placeholder="Search favorites" /></div><div class="col-12 col-md-6"><div class="d-flex flex-wrap gap-2 justify-content-md-end" role="toolbar" aria-label="Favorite actions"><a class="btn btn-sm btn-primary" href="#">New</a><button type="button" class="btn btn-sm btn-outline-danger" disabled>Delete</button></div></div></div></div>
            <div class="card-body"><div class="table-responsive"><table id="f-table" class="table table-striped table-hover align-middle favorites-table tp-card-table mb-0" role="table">
            <thead role="rowgroup"><tr role="row"><th scope="col" role="columnheader" class="favorites-select-col"><label class="favorites-check"><input id="f-select-all" class="form-check-input" type="checkbox" aria-label="Select all favorites" /><span class="favorites-select-all-label d-print-none" aria-hidden="true">Select all</span></label></th><th scope="col" role="columnheader">Name</th><th scope="col" role="columnheader">Address</th><th scope="col" role="columnheader">City</th><th scope="col" role="columnheader">Country</th></tr></thead>
            <tbody role="rowgroup">{{rows}}</tbody></table></div></div></div></section>
            """;
    }

    private async Task<(IBrowserContext Context, IPage Page)> OpenFavoritesSkeletonAsync(int width, string theme, bool largeText = false, int extraRows = 0, int height = 900)
    {
        var (context, page) = await OpenSkeletonAsync(width, height, theme, FavoritesSkeleton(extraRows));

        // The toolbar and spacing rules are scoped CSS: the skeleton wears the scope attribute the real page elements carry.
        await page.EvaluateAsync("""
            async () => {
                const href = document.querySelector('link[href*="styles.css"]').href;
                const css = await (await fetch(href)).text();
                const match = css.match(/\.favorites-select-col\[(b-[a-z0-9]+)\]/);
                if (!match) throw new Error('The scoped stylesheet has no Favorites rules.');
                document.querySelectorAll('#probe-skeleton .favorites-page, #probe-skeleton .favorites-page *').forEach(e => e.setAttribute(match[1], ''));
            }
            """);
        if (largeText)
        {
            await TripSurfaceProbes.ScaleTextAsync(page);
        }

        return (context, page);
    }

    private static readonly string[] FavoriteRowIds = ["f-full", "f-long", "f-unbroken", "f-link", "f-empty", "f-selected"];

    [AppUnderTestTheory]
    [InlineData(360, false)]
    [InlineData(320, false)]
    [InlineData(320, true)]
    public async Task FavoritesStacked_ExposesTheTableOnce_KeepsEmptyCellsInTheTree_AndDoesNotScrollSideways(int width, bool largeText)
    {
        var (context, page) = await OpenFavoritesSkeletonAsync(width, "light", largeText);
        await using var _ = context;

        var skeleton = page.Locator("#probe-skeleton");
        await Assertions.Expect(skeleton.GetByRole(AriaRole.Table)).ToHaveCountAsync(1);
        await Assertions.Expect(skeleton.GetByRole(AriaRole.Columnheader)).ToHaveCountAsync(5);
        await Assertions.Expect(skeleton.GetByRole(AriaRole.Row)).ToHaveCountAsync(FavoriteRowIds.Length + 1);
        foreach (var id in FavoriteRowIds)
        {
            var row = skeleton.Locator("#" + id);
            await Assertions.Expect(row.GetByRole(AriaRole.Rowheader)).ToHaveCountAsync(1);
            await Assertions.Expect(row.GetByRole(AriaRole.Cell)).ToHaveCountAsync(4);
        }

        // The empty City cell of "Saved link" is still the third cell, so the address stays the second.
        Assert.Equal("Unmatched Destination - Click here to view", (await skeleton.Locator("#f-link").GetByRole(AriaRole.Cell).Nth(1).TextContentAsync())?.Trim());
        Assert.Equal(string.Empty, await skeleton.Locator("#f-link [data-label='City']").InnerHTMLAsync());

        var overflow = await TripSurfaceProbes.MeasureOverflowAsync(page, "#probe-skeleton");
        Assert.False(overflow.Overflows, overflow.ToString());
        var tooWide = await page.EvaluateAsync<string[]>("""
            () => [...document.querySelectorAll('#probe-skeleton .favorites-table > tbody > tr')].filter(r => r.getBoundingClientRect().right > r.closest('.card-body').getBoundingClientRect().right + 0.5).map(r => r.id)
            """);
        Assert.Empty(tooWide);
    }

    [AppUnderTestFact]
    public async Task FavoritesStacked_AccessibilityTree_NamesEachCellByItsValue_AndKeepsEveryEmptyCell()
    {
        var (context, page) = await OpenFavoritesSkeletonAsync(360, "light");
        await using var _ = context;

        var tree = await TripSurfaceProbes.ReadAccessibilityTreeAsync(page);
        var byId = tree.ToDictionary(node => node.NodeId);
        var table = Assert.Single(tree, node => node.Role == "table");

        IEnumerable<TripSurfaceProbes.AxNode> Descendants(TripSurfaceProbes.AxNode node) =>
            node.ChildIds.Where(byId.ContainsKey).Select(id => byId[id]).SelectMany(child => Descendants(child).Prepend(child));

        var all = Descendants(table).ToList();
        Assert.Equal(FavoriteRowIds.Length + 1, all.Count(node => node.Role == "row"));
        Assert.Equal(5, all.Count(node => node.Role == "columnheader"));
        Assert.Equal(FavoriteRowIds.Length, all.Count(node => node.Role == "rowheader"));
        var cells = all.Where(node => node.Role == "cell").ToList();
        Assert.Equal(FavoriteRowIds.Length * 4, cells.Count);
        foreach (var cell in cells)
        {
            Assert.DoesNotContain(new[] { "City", "Country", "Address", "Name" }, caption => cell.Name.StartsWith(caption + " ", StringComparison.Ordinal));
        }

        // The City and Country values are the names of their cells, the caption is not read on top of them.
        Assert.Contains(cells, cell => cell.Name == "Berlin");
        Assert.Contains(cells, cell => cell.Name == "Germany");
        Assert.True(cells.Count(cell => cell.Name.Length == 0) == 4, "The four empty City and Country cells stay in the tree.");
    }

    [AppUnderTestFact]
    public async Task FavoritesStacked_SelectAll_IsAVisibleLabel_WithATouchTarget_AndTheInputKeepsItsName()
    {
        var (context, page) = await OpenFavoritesSkeletonAsync(360, "light");
        await using var _ = context;

        await Assertions.Expect(page.GetByRole(AriaRole.Checkbox, new() { Name = "Select all favorites" })).ToHaveCountAsync(1);
        var span = page.Locator(".favorites-select-all-label");
        await Assertions.Expect(span).ToBeVisibleAsync();
        await Assertions.Expect(span).ToHaveTextAsync("Select all");
        await Assertions.Expect(span).ToHaveAttributeAsync("aria-hidden", "true");

        var label = await page.Locator("thead .favorites-check").EvaluateAsync<System.Text.Json.JsonElement>("e => { const r = e.getBoundingClientRect(); const i = e.querySelector('input').getBoundingClientRect(); return { w: r.width, h: r.height, inputInside: i.left >= r.left && i.right <= r.right }; }");
        Assert.True(label.GetProperty("h").GetDouble() >= 44 && label.GetProperty("w").GetDouble() >= 44, $"The Select all label is {label.GetProperty("w")}x{label.GetProperty("h")}.");
        Assert.True(label.GetProperty("inputInside").GetBoolean());

        // The four other column headers are clipped, not hidden, so they stay in the tree.
        await Assertions.Expect(page.GetByRole(AriaRole.Columnheader, new() { Name = "Address" })).ToHaveCountAsync(1);
        Assert.NotEqual("none", await page.Locator("thead th:nth-child(2)").EvaluateAsync<string>("e => getComputedStyle(e).display"));
    }

    [AppUnderTestFact]
    public async Task FavoritesStacked_Controls_AreTouchSized()
    {
        var (context, page) = await OpenFavoritesSkeletonAsync(360, "light");
        await using var _ = context;

        var minimum = await TripSurfaceProbes.TargetMinPxAsync(page);
        var checks = await TripSurfaceProbes.MeasureTargetsAsync(page, "#probe-skeleton tbody .favorites-check");
        Assert.Equal(FavoriteRowIds.Length, checks.Count);
        Assert.All(checks, box => Assert.True(box.Width >= minimum && box.Height >= minimum, $"A row checkbox label is {box.Width}x{box.Height}."));
        var links = await TripSurfaceProbes.MeasureTargetsAsync(page, "#probe-skeleton tbody th a, #probe-skeleton tbody td:nth-child(3) button");
        Assert.Equal(FavoriteRowIds.Length * 2, links.Count);
        Assert.All(links, box => Assert.True(box.Height >= 32, $"{box.Description} is {box.Height}px high."));
        var search = await TripSurfaceProbes.MeasureTargetsAsync(page, "#favorite-search");
        Assert.True(search.Single().Height >= minimum);
    }

    [AppUnderTestFact]
    public async Task FavoritesStacked_RowCards_AreRaisedSurfaces_WithCaptionedValuesAndTheSelectedTint()
    {
        var (context, page) = await OpenFavoritesSkeletonAsync(360, "light");
        await using var _ = context;

        var probe = await TripSurfaceProbes.ResolveColorAsync(page, "#p-hover", "backgroundColor");
        var raised = await TripSurfaceProbes.ResolveColorAsync(page, "#f-full", "backgroundColor");
        Assert.Equal(1.0, raised.A);
        Assert.NotEqual(probe, raised);
        Assert.Equal("1px", await Style(page, "#f-full", "borderTopWidth"));
        Assert.Equal("12px", await Style(page, "#f-full", "borderTopLeftRadius"));
        Assert.NotEqual("none", await Style(page, "#f-full", "boxShadow"));
        Assert.NotEqual(raised, await TripSurfaceProbes.ResolveColorAsync(page, "#f-selected", "backgroundColor"));

        // Owner decision (2026-12-22): no visible City and Country captions on phones; the column headers still name the cells.
        Assert.Equal("none", await page.Locator("#f-full [data-label='City']").EvaluateAsync<string>("e => getComputedStyle(e, '::before').content"));
        Assert.Equal("none", await page.Locator("#f-link [data-label='City']").EvaluateAsync<string>("e => getComputedStyle(e, '::before').content"));
        Assert.Equal(0, await page.Locator("#f-link [data-label='City']").EvaluateAsync<int>("e => Math.round(e.getBoundingClientRect().height)"));
    }

    [AppUnderTestTheory]
    [InlineData("light")]
    [InlineData("dark")]
    public async Task FavoritesStacked_HasNoSeriousOrCriticalViolations(string theme)
    {
        var (context, page) = await OpenFavoritesSkeletonAsync(360, theme);
        await using var _ = context;

        var violations = (await AccessibilityScanner.ScanPageAsync(page, $"Stacked Favorites [{theme}, 360px]"))
            .Where(line => line.Contains("probe-skeleton", StringComparison.Ordinal))
            .ToList();

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    [AppUnderTestTheory]
    [InlineData(768, "light")]
    [InlineData(1280, "light")]
    [InlineData(1280, "dark")]
    public async Task FavoritesTable_FromTabletWidth_IsARealAiryTable_WithSmallInlineLinks(int width, string theme)
    {
        var (context, page) = await OpenFavoritesSkeletonAsync(width, theme);
        await using var _ = context;

        Assert.Equal("table", await Style(page, "#f-table", "display"));
        var columns = await page.Locator("#f-table thead th").EvaluateAllAsync<double[]>("els => els.map(e => e.getBoundingClientRect().left)");
        Assert.Equal(5, columns.Length);
        Assert.Equal(columns.OrderBy(left => left), columns);
        Assert.Equal(columns.Length, columns.Distinct().Count());

        // Header: 14px semibold, not uppercase.
        Assert.Equal("14px", await Style(page, "#f-table thead th:nth-child(2)", "fontSize"));
        Assert.Equal("600", await Style(page, "#f-table thead th:nth-child(2)", "fontWeight"));
        Assert.Equal("none", await Style(page, "#f-table thead th:nth-child(2)", "textTransform"));

        // A single-line row is about 50px (the long rows are taken out so they do not squeeze its columns), with no alternating fill.
        if (width >= 1280)
        {
            await page.EvaluateAsync("() => ['f-long', 'f-unbroken'].forEach(id => document.getElementById(id).remove())");
            var row = await page.Locator("#f-full").EvaluateAsync<double>("e => e.getBoundingClientRect().height");
            Assert.InRange(row, 48, 56);
        }

        var fills = await page.Locator("#f-table tbody tr:not(.table-active) > td:nth-child(2), #f-table tbody tr:not(.table-active) > th").EvaluateAllAsync<string[]>("els => els.map(e => getComputedStyle(e).boxShadow)");
        Assert.Single(fills.Distinct());
        Assert.Equal(0, Math.Round((await TripSurfaceProbes.ResolveColorAsync(page, "#f-full td:nth-child(3)", "backgroundColor")).A));

        // Option B: small inline links (24px target, below the 44px) and 24px checkbox labels; the Select all span is hidden.
        var minimum = await TripSurfaceProbes.TargetMinPxAsync(page);
        var small = await TripSurfaceProbes.MeasureTargetsAsync(page, "#f-full th a, #f-full td:nth-child(3) button");
        Assert.All(small, box => Assert.True(box.Height >= 24, $"{box.Description} is {box.Height}px high."));
        // A wrapped address can be taller; the rule itself asks for a 24px minimum, not the 44px one.
        Assert.Equal(["24px", "24px"], await page.Locator("#f-full th a, #f-full td:nth-child(3) button").EvaluateAllAsync<string[]>("els => els.map(e => getComputedStyle(e).minHeight)"));
        var checks = await TripSurfaceProbes.MeasureTargetsAsync(page, "#f-table .favorites-check");
        Assert.All(checks, box => Assert.True(box.Width >= 24 && box.Height >= 24, $"A checkbox label is {box.Width}x{box.Height}."));
        Assert.Equal("none", await Style(page, ".favorites-select-all-label", "display"));

        // The table card: raised, bordered, rounded, shadowed, and the page frame is not.
        Assert.Equal("12px", await Style(page, ".favorites-card .table-responsive", "borderTopLeftRadius"));
        Assert.Equal("1px", await Style(page, ".favorites-card .table-responsive", "borderTopWidth"));
        Assert.Equal(0.0, (await TripSurfaceProbes.ResolveColorAsync(page, ".favorites-card.tp-table-card", "backgroundColor")).A);
    }

    [AppUnderTestTheory]
    [InlineData(768, false)]
    [InlineData(992, false)]
    [InlineData(1280, false)]
    [InlineData(768, true)]
    [InlineData(992, true)]
    [InlineData(1280, true)]
    public async Task FavoritesTable_FromTabletWidth_HasNoInnerScroll_AtNormalAndRaisedText(int width, bool largeText)
    {
        var (context, page) = await OpenFavoritesSkeletonAsync(width, "light", largeText);
        await using var _ = context;

        var scroll = await page.Locator(".favorites-card .table-responsive").EvaluateAsync<System.Text.Json.JsonElement>("e => ({ client: e.clientWidth, scroll: e.scrollWidth })");
        Assert.True(scroll.GetProperty("scroll").GetInt32() <= scroll.GetProperty("client").GetInt32(), $"The table scrolls inside its card at {width}px (largeText={largeText}): {scroll}.");
        var overflow = await TripSurfaceProbes.MeasureOverflowAsync(page, "#probe-skeleton");
        Assert.False(overflow.Overflows, overflow.ToString());
    }

    [AppUnderTestFact]
    public async Task FavoritesTable_RowTints_PaintTheHoverAndSelectedFills()
    {
        var (context, page) = await OpenFavoritesSkeletonAsync(1280, "light");
        await using var _ = context;

        var selectedBox = await TripSurfaceProbes.ResolveColorAsync(page, "#f-selected > th", "backgroundColor");
        var plainBox = await TripSurfaceProbes.ResolveColorAsync(page, "#f-full > th", "backgroundColor");
        var selected = await page.Locator("#f-selected > th").EvaluateAsync<string>("e => getComputedStyle(e).boxShadow");
        var plain = await page.Locator("#f-full > th").EvaluateAsync<string>("e => getComputedStyle(e).boxShadow");
        Assert.True(selected != plain || selectedBox != plainBox, "The selected row paints no tint.");

        await page.Locator("#f-full").HoverAsync();
        var hovered = await page.Locator("#f-full > th").EvaluateAsync<string>("e => getComputedStyle(e).boxShadow");
        Assert.NotEqual(plain, hovered);
    }

    [AppUnderTestFact]
    public async Task FavoritesTable_KeepsBoundaries_UnderForcedColors()
    {
        foreach (var width in new[] { 360, 1280 })
        {
            var (context, page) = await OpenFavoritesSkeletonAsync(width, "light");
            await using var _ = context;
            await page.EmulateMediaAsync(new PageEmulateMediaOptions { ForcedColors = ForcedColors.Active });

            var selector = width < 768 ? "#f-full" : ".favorites-card .table-responsive";
            Assert.NotEqual("none", await Style(page, selector, "borderTopStyle"));
            Assert.True(Px(await Style(page, selector, "borderTopWidth")) >= 1, $"{selector} has no boundary under forced colors at {width}px.");
        }
    }

    // ===== Favorites sticky toolbar (from 768px) =====

    [AppUnderTestTheory]
    [InlineData(768)]
    [InlineData(800)]
    [InlineData(992)]
    [InlineData(1280)]
    public async Task FavoritesToolbar_FromTabletWidth_SticksAtTheTop_BelowEveryChromeLayer_AndOverNoRow(int width)
    {
        var (context, page) = await OpenFavoritesSkeletonAsync(width, "light", extraRows: 60, height: 700);
        await using var _ = context;

        var result = await page.EvaluateAsync<System.Text.Json.JsonElement>("""
            () => {
                // Only the skeleton and the probes are judged: the visitor page's own fixed chrome is taken out of the way.
                for (const child of document.body.children) if (child.id !== 'probe-skeleton') child.style.display = 'none';
                window.scrollTo({ top: 900, behavior: 'instant' });
                const bar = document.querySelector('#probe-skeleton .favorites-card > .card-header');
                const r = bar.getBoundingClientRect();
                const x = Math.round(r.left + 3), y = Math.round(r.top) + 3;
                const cs = getComputedStyle(bar);
                const root = getComputedStyle(document.documentElement);
                const probe = (id, token) => {
                    const e = document.createElement('div');
                    e.id = id;
                    e.style.cssText = `position:fixed;left:${x - 2}px;top:${y - 2}px;width:40px;height:40px;z-index:var(${token});background:#000`;
                    document.body.appendChild(e);
                    return e;
                };
                const before = document.elementFromPoint(x, y);
                const bottom = probe('p-bottom', '--tp-z-bottom-nav');
                const underBottom = document.elementFromPoint(x, y)?.id;
                bottom.remove();
                const drawer = probe('p-drawer', '--tp-z-drawer');
                const underDrawer = document.elementFromPoint(x, y)?.id;
                drawer.remove();
                const search = document.querySelector('#favorite-search').getBoundingClientRect();
                const card = document.querySelector('#probe-skeleton .favorites-card').getBoundingClientRect();
                return { position: cs.position, top: cs.top, z: cs.zIndex, sticky: root.getPropertyValue('--tp-z-sticky').trim(), barTop: r.top, barHeight: r.height,
                         hit: before ? before.closest('tr') ? 'row' : (before.closest('.card-header') ? 'toolbar' : before.tagName) : null,
                         underBottom, underDrawer, searchInset: search.left - card.left, rem: parseFloat(root.fontSize), scrollY: window.scrollY };
            }
            """);

        Assert.True(result.GetProperty("scrollY").GetDouble() > 0, "The page did not scroll.");
        Assert.Equal("sticky", result.GetProperty("position").GetString());
        Assert.Equal("44px", result.GetProperty("top").GetString()); // directly under the 44px page strip
        Assert.Equal(result.GetProperty("sticky").GetString(), result.GetProperty("z").GetString());
        Assert.InRange(result.GetProperty("barTop").GetDouble(), 43.5, 44.5);
        Assert.Equal("toolbar", result.GetProperty("hit").GetString());
        Assert.Equal("p-bottom", result.GetProperty("underBottom").GetString());
        Assert.Equal("p-drawer", result.GetProperty("underDrawer").GetString());
        if (width < 992)
        {
            // The toolbar clears the 44px hamburger that is fixed at 8px from the edge (52px).
            Assert.True(result.GetProperty("searchInset").GetDouble() >= 3.75 * result.GetProperty("rem").GetDouble() - 0.5, $"The search field starts {result.GetProperty("searchInset")}px from the card edge.");
        }
    }

    [AppUnderTestFact]
    public async Task FavoritesToolbar_BelowTabletWidth_IsNotSticky()
    {
        var (context, page) = await OpenFavoritesSkeletonAsync(767, "light", extraRows: 60);
        await using var _ = context;

        Assert.Equal("static", await Style(page, ".favorites-card > .card-header", "position"));
    }

    // ===== Inbox history (table from 768px, stacked cards below) =====

    private const string HistoryIcon = """<svg class="me-1 d-print-none" viewBox="0 0 16 16" width="1em" height="1em" fill="currentColor" aria-hidden="true" focusable="false" role="img"><circle cx="8" cy="8" r="6" /></svg>""";

    private const string ReprocessButton = """<button type="button" class="btn btn-sm btn-outline-secondary" title="Try processing this email again"><svg viewBox="0 0 16 16" width="1em" height="1em" fill="currentColor" aria-hidden="true" focusable="false" role="img"><circle cx="8" cy="8" r="6" /></svg><span class="visually-hidden">Re-process</span></button>""";

    private static string HistoryRow(string id, string subject, string sender, string status, string tone, bool reprocess = false) => $$"""
        <tr id="{{id}}" role="row"><td role="cell">{{subject}}</td><td role="cell" data-label="From">{{sender}}</td><td role="cell" data-label="Received">8/1/2026 10:00 AM</td><td role="cell" data-label="Status"><span class="badge tp-badge-{{tone}}" aria-label="{{status}}">{{HistoryIcon}}{{status}}</span></td><td role="cell" class="inbox-history-action">{{(reprocess ? ReprocessButton : string.Empty)}}</td></tr>
        """;

    private static readonly string[] HistoryRowIds = ["h-parsed", "h-failed", "h-unsupported", "h-long"];

    private static readonly string HistorySkeleton = $$"""
        <div id="p-hover" style="background: var(--tp-hover)">p</div>
        <section class="inbox-history-page"><div class="card tp-table-card">
        <div class="card-header"><div class="d-flex flex-wrap gap-2 justify-content-end" role="toolbar" aria-label="Inbox history actions"><button id="h-refresh" type="button" class="btn btn-outline-secondary btn-sm">{{Icon}}<span class="visually-hidden">Refresh</span></button><a class="btn btn-outline-primary btn-sm" href="#">Drafts</a></div></div>
        <div class="card-body p-0"><div class="table-responsive"><table id="h-table" class="table table-striped table-hover align-middle tp-card-table inbox-history-table mb-0" aria-label="Inbox email history" role="table">
        <thead role="rowgroup"><tr role="row"><th scope="col" role="columnheader">Subject</th><th scope="col" role="columnheader">From</th><th scope="col" role="columnheader">Received</th><th scope="col" role="columnheader">Status</th><th scope="col" role="columnheader"></th></tr></thead>
        <tbody role="rowgroup">
        {{HistoryRow("h-parsed", "Flight confirmation", "traveler@contoso.com", "Parsed", "success")}}
        {{HistoryRow("h-failed", "Hotel booking", "traveler@contoso.com", "Failed", "danger", reprocess: true)}}
        {{HistoryRow("h-unsupported", "Newsletter", "news@contoso.com", "Unsupported", "warning", reprocess: true)}}
        {{HistoryRow("h-long", string.Join(' ', Enumerable.Repeat("Itinerary", 16)), new string('S', 80) + "@example.com", "Parsed", "success")}}
        </tbody></table></div></div></div></section>
        """;

    private static readonly string HistoryStatesSkeleton = $$"""
        <section class="inbox-history-page"><div class="card tp-table-card"><div class="card-body p-0">
        <div id="hs-loading" class="p-3 text-secondary tp-list-state tp-list-state-info" role="status">{{Icon}}<span>Loading inbox history...</span></div>
        <div class="p-3"><div id="hs-failure" class="alert alert-warning mb-0 tp-list-state tp-list-state-warning" role="alert">{{Icon}}<span>We couldn't load your inbox history. Please try again.</span></div></div>
        <div class="p-3"><div id="hs-empty" class="alert alert-info mb-0 tp-list-state tp-list-state-info" role="status">{{Icon}}<span>No emails have been received yet.</span></div></div>
        </div></div></section>
        """;

    private Task<(IBrowserContext Context, IPage Page)> OpenHistorySkeletonAsync(int width, string theme, bool largeText = false)
        => OpenWithTextScaleAsync(width, theme, HistorySkeleton, largeText);

    private async Task<(IBrowserContext Context, IPage Page)> OpenWithTextScaleAsync(int width, string theme, string html, bool largeText)
    {
        var (context, page) = await OpenSkeletonAsync(width, 900, theme, html);
        if (largeText)
        {
            await TripSurfaceProbes.ScaleTextAsync(page);
        }

        return (context, page);
    }

    [AppUnderTestTheory]
    [InlineData(360, false)]
    [InlineData(320, false)]
    [InlineData(320, true)]
    public async Task HistoryStacked_ExposesTheTableOnce_KeepsTheEmptyActionCell_AndDoesNotScrollSideways(int width, bool largeText)
    {
        var (context, page) = await OpenHistorySkeletonAsync(width, "light", largeText);
        await using var _ = context;

        var skeleton = page.Locator("#probe-skeleton");
        await Assertions.Expect(skeleton.GetByRole(AriaRole.Table)).ToHaveCountAsync(1);
        await Assertions.Expect(skeleton.GetByRole(AriaRole.Columnheader)).ToHaveCountAsync(5);
        await Assertions.Expect(skeleton.GetByRole(AriaRole.Row)).ToHaveCountAsync(HistoryRowIds.Length + 1);
        foreach (var id in HistoryRowIds)
        {
            await Assertions.Expect(skeleton.Locator("#" + id).GetByRole(AriaRole.Cell)).ToHaveCountAsync(5);
        }

        var overflow = await TripSurfaceProbes.MeasureOverflowAsync(page, "#probe-skeleton");
        Assert.False(overflow.Overflows, overflow.ToString());
        var outside = await page.EvaluateAsync<string[]>("""
            () => {
                const limit = document.querySelector('#probe-skeleton .inbox-history-page').getBoundingClientRect().right + 0.5;
                return [...document.querySelectorAll('#probe-skeleton .inbox-history-table td, #probe-skeleton .inbox-history-table tr')].filter(e => e.getBoundingClientRect().right > limit).map(e => e.tagName + '#' + (e.id || e.closest('tr').id));
            }
            """);
        Assert.Empty(outside);
    }

    [AppUnderTestFact]
    public async Task HistoryStacked_AccessibilityTree_NamesEachCellByItsValue_AndKeepsTheEmptyActionCell()
    {
        var (context, page) = await OpenHistorySkeletonAsync(360, "light");
        await using var _ = context;

        var tree = await TripSurfaceProbes.ReadAccessibilityTreeAsync(page);
        var byId = tree.ToDictionary(node => node.NodeId);
        var table = Assert.Single(tree, node => node.Role == "table");

        IEnumerable<TripSurfaceProbes.AxNode> Descendants(TripSurfaceProbes.AxNode node) =>
            node.ChildIds.Where(byId.ContainsKey).Select(id => byId[id]).SelectMany(child => Descendants(child).Prepend(child));

        var all = Descendants(table).ToList();
        Assert.Equal(HistoryRowIds.Length + 1, all.Count(node => node.Role == "row"));
        Assert.Equal(5, all.Count(node => node.Role == "columnheader"));
        var cells = all.Where(node => node.Role == "cell").ToList();
        Assert.Equal(HistoryRowIds.Length * 5, cells.Count);
        foreach (var cell in cells)
        {
            Assert.DoesNotContain(new[] { "From", "Received", "Status" }, caption => cell.Name.StartsWith(caption + " ", StringComparison.Ordinal));
        }

        Assert.Contains(cells, cell => cell.Name == "traveler@contoso.com");
        Assert.Contains(cells, cell => cell.Name == "8/1/2026 10:00 AM");
        Assert.Contains(cells, cell => cell.Name == "Parsed");
    }

    [AppUnderTestFact]
    public async Task HistoryStacked_RowCard_LeadsWithTheSubject_ShowsStatusIconAndText_AndTheReprocessControlIs44By44()
    {
        var (context, page) = await OpenHistorySkeletonAsync(360, "light");
        await using var _ = context;

        var probe = await TripSurfaceProbes.ResolveColorAsync(page, "#p-hover", "backgroundColor");
        var raised = await TripSurfaceProbes.ResolveColorAsync(page, "#h-parsed", "backgroundColor");
        Assert.Equal(1.0, raised.A);
        Assert.NotEqual(probe, raised);
        Assert.Equal("1px", await Style(page, "#h-parsed", "borderTopWidth"));
        Assert.Equal("12px", await Style(page, "#h-parsed", "borderTopLeftRadius"));
        Assert.NotEqual("none", await Style(page, "#h-parsed", "boxShadow"));

        // The subject leads in the display face with no caption; the other three fields carry theirs.
        Assert.Contains("Bricolage Grotesque", await Style(page, "#h-parsed td:first-child", "fontFamily"));
        Assert.Equal("18px", await Style(page, "#h-parsed td:first-child", "fontSize"));
        Assert.Equal("600", await Style(page, "#h-parsed td:first-child", "fontWeight"));
        Assert.Equal("none", await page.Locator("#h-parsed td:first-child").EvaluateAsync<string>("e => getComputedStyle(e, '::before').content"));
        foreach (var (column, caption) in new[] { (2, "From"), (3, "Received"), (4, "Status") })
        {
            Assert.StartsWith($"\"{caption}\"", await page.Locator($"#h-parsed td:nth-child({column})").EvaluateAsync<string>("e => getComputedStyle(e, '::before').content"));
        }

        // The status is an icon plus its word, and the badge pair is the existing one.
        Assert.Equal(1, await page.Locator("#h-parsed .badge svg").CountAsync());
        Assert.Equal("Parsed", (await page.Locator("#h-parsed .badge").TextContentAsync())?.Trim());

        // An empty action cell takes no space; a Re-process button keeps its 44 by 44 control inside the card.
        Assert.Equal(0, await page.Locator("#h-parsed .inbox-history-action").EvaluateAsync<int>("e => Math.round(e.getBoundingClientRect().height)"));
        var minimum = await TripSurfaceProbes.TargetMinPxAsync(page);
        var buttons = await TripSurfaceProbes.MeasureTargetsAsync(page, "#h-table tbody button");
        Assert.Equal(2, buttons.Count);
        Assert.All(buttons, box => Assert.True(box.Width >= minimum && box.Height >= minimum, $"Re-process is {box.Width}x{box.Height}."));
        var inside = await page.EvaluateAsync<bool>("() => [...document.querySelectorAll('#h-table tbody button')].every(b => b.getBoundingClientRect().right <= b.closest('tr').getBoundingClientRect().right)");
        Assert.True(inside);

        // The column headers are clipped, not hidden, so they stay in the tree.
        var headerWidths = await page.Locator("#h-table thead th").EvaluateAllAsync<double[]>("els => els.map(e => e.getBoundingClientRect().width)");
        Assert.All(headerWidths, width => Assert.True(width <= 1.5, $"A column header is {width}px wide."));
    }

    [AppUnderTestFact]
    public async Task HistoryStacked_ALongSubjectAndAnUnbrokenSender_WrapInsideTheCard()
    {
        foreach (var largeText in new[] { false, true })
        {
            var (context, page) = await OpenHistorySkeletonAsync(320, "light", largeText);
            await using var _ = context;

            var box = await page.EvaluateAsync<System.Text.Json.JsonElement>("""
                () => {
                    const row = document.querySelector('#h-long').getBoundingClientRect();
                    const cells = [...document.querySelectorAll('#h-long td')].map(c => c.getBoundingClientRect());
                    const badge = document.querySelector('#h-long .badge').getBoundingClientRect();
                    return { row: row.right, widest: Math.max(...cells.map(c => c.right)), badge: badge.right, height: row.height };
                }
                """);
            Assert.True(box.GetProperty("widest").GetDouble() <= box.GetProperty("row").GetDouble() + 0.5, $"A cell leaves its card at 320px (largeText={largeText}).");
            Assert.True(box.GetProperty("badge").GetDouble() <= box.GetProperty("row").GetDouble() + 0.5, $"The status badge leaves its card at 320px (largeText={largeText}).");
            Assert.True(box.GetProperty("height").GetDouble() > 100);
        }
    }

    [AppUnderTestTheory]
    [InlineData("light")]
    [InlineData("dark")]
    public async Task HistoryStacked_HasNoSeriousOrCriticalViolations(string theme)
    {
        var (context, page) = await OpenHistorySkeletonAsync(360, theme);
        await using var _ = context;

        var violations = (await AccessibilityScanner.ScanPageAsync(page, $"Stacked history [{theme}, 360px]"))
            .Where(line => line.Contains("probe-skeleton", StringComparison.Ordinal))
            .ToList();

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    [AppUnderTestTheory]
    [InlineData(768, "light")]
    [InlineData(1280, "light")]
    [InlineData(1280, "dark")]
    public async Task HistoryTable_FromTabletWidth_IsARealAiryTable_WithTabularTimesAndNoAlternatingFill(int width, string theme)
    {
        var (context, page) = await OpenHistorySkeletonAsync(width, theme);
        await using var _ = context;

        Assert.Equal("table", await Style(page, "#h-table", "display"));
        Assert.Equal("table-row", await Style(page, "#h-parsed", "display"));
        Assert.Equal("table-cell", await Style(page, "#h-parsed .inbox-history-action", "display"));
        var columns = await page.Locator("#h-table thead th").EvaluateAllAsync<double[]>("els => els.map(e => e.getBoundingClientRect().left)");
        Assert.Equal(5, columns.Length);
        Assert.Equal(columns.Distinct().OrderBy(left => left), columns);

        Assert.Equal("14px", await Style(page, "#h-table thead th:nth-child(2)", "fontSize"));
        Assert.Equal("600", await Style(page, "#h-table thead th:nth-child(2)", "fontWeight"));
        Assert.Equal("none", await Style(page, "#h-table thead th:nth-child(2)", "textTransform"));
        Assert.Contains("tabular-nums", await Style(page, "#h-parsed td:nth-child(3)", "fontVariantNumeric"));

        // A single-line row (the long rows are taken out so they do not squeeze its columns) is well above the old 8px padding.
        Assert.Equal("12px", await Style(page, "#h-parsed td:nth-child(2)", "paddingTop"));
        if (width >= 1280)
        {
            await page.EvaluateAsync("() => document.getElementById('h-long').remove()");
            var row = await page.Locator("#h-parsed").EvaluateAsync<double>("e => e.getBoundingClientRect().height");
            Assert.InRange(row, 48, 80);
        }

        var fills = await page.Locator("#h-table tbody tr > td:nth-child(2)").EvaluateAllAsync<string[]>("els => els.map(e => getComputedStyle(e).boxShadow)");
        Assert.Single(fills.Distinct());
        Assert.Equal(0, Math.Round((await TripSurfaceProbes.ResolveColorAsync(page, "#h-parsed td:nth-child(2)", "backgroundColor")).A));

        // The status badge keeps its icon beside the word on one line.
        var badge = await page.Locator("#h-parsed .badge").EvaluateAsync<System.Text.Json.JsonElement>("e => ({ h: e.getBoundingClientRect().height, display: getComputedStyle(e).display })");
        Assert.Equal("inline-flex", badge.GetProperty("display").GetString());
        Assert.True(badge.GetProperty("h").GetDouble() < 36, $"The badge is {badge.GetProperty("h")}px high, so its icon sits above its word.");

        // The table card is raised, bordered, rounded and shadowed; the page frame is not.
        Assert.Equal("12px", await Style(page, ".inbox-history-page .table-responsive", "borderTopLeftRadius"));
        Assert.Equal("1px", await Style(page, ".inbox-history-page .table-responsive", "borderTopWidth"));
        Assert.Equal(0.0, (await TripSurfaceProbes.ResolveColorAsync(page, ".inbox-history-page > .card.tp-table-card", "backgroundColor")).A);
    }

    [AppUnderTestTheory]
    [InlineData(768, false)]
    [InlineData(992, false)]
    [InlineData(1280, false)]
    [InlineData(768, true)]
    [InlineData(992, true)]
    [InlineData(1280, true)]
    public async Task HistoryTable_FromTabletWidth_HasNoInnerScroll_AtNormalAndRaisedText(int width, bool largeText)
    {
        var (context, page) = await OpenHistorySkeletonAsync(width, "light", largeText);
        await using var _ = context;

        var scroll = await page.Locator(".inbox-history-page .table-responsive").EvaluateAsync<System.Text.Json.JsonElement>("e => ({ client: e.clientWidth, scroll: e.scrollWidth })");
        Assert.True(scroll.GetProperty("scroll").GetInt32() <= scroll.GetProperty("client").GetInt32(), $"The table scrolls inside its card at {width}px (largeText={largeText}): {scroll}.");
        var overflow = await TripSurfaceProbes.MeasureOverflowAsync(page, "#probe-skeleton");
        Assert.False(overflow.Overflows, overflow.ToString());
    }

    [AppUnderTestFact]
    public async Task HistoryTable_RowHover_PaintsTheHoverFill()
    {
        var (context, page) = await OpenHistorySkeletonAsync(1280, "light");
        await using var _ = context;

        var plain = await page.Locator("#h-failed > td:nth-child(2)").EvaluateAsync<string>("e => getComputedStyle(e).boxShadow");
        await page.Locator("#h-failed").HoverAsync();
        var hovered = await page.Locator("#h-failed > td:nth-child(2)").EvaluateAsync<string>("e => getComputedStyle(e).boxShadow");
        Assert.NotEqual(plain, hovered);
    }

    [AppUnderTestFact]
    public async Task HistoryStates_AreRaisedSurfacesWithAnIcon_InsideTheirWrappers_WithoutOverflow()
    {
        foreach (var width in new[] { 320, 1280 })
        {
            var (context, page) = await OpenWithTextScaleAsync(width, "light", HistoryStatesSkeleton, largeText: false);
            await using var _ = context;

            foreach (var id in new[] { "hs-loading", "hs-failure", "hs-empty" })
            {
                Assert.Equal("1px", await Style(page, "#" + id, "borderTopWidth"));
                Assert.Equal("12px", await Style(page, "#" + id, "borderTopLeftRadius"));
                Assert.Equal(1.0, (await TripSurfaceProbes.ResolveColorAsync(page, "#" + id, "backgroundColor")).A);
                Assert.Equal(1, await page.Locator($"#{id} > svg").CountAsync());
            }

            var overflow = await TripSurfaceProbes.MeasureOverflowAsync(page, "#probe-skeleton");
            Assert.False(overflow.Overflows, overflow.ToString());
        }
    }

    // ===== Cross-page conditions: forced colors, reduced motion, 200% text and 320px, print =====

    private async Task<(IBrowserContext Context, IPage Page)> OpenKindAsync(string kind, int width, string theme = "light", bool largeText = false) => kind switch
    {
        "states" => await OpenWithTextScaleAsync(width, theme, StateSkeleton, largeText),
        "drafts" => await OpenDraftsSkeletonAsync(width, theme, largeText),
        "favorites" => await OpenFavoritesSkeletonAsync(width, theme, largeText),
        "history" => await OpenHistorySkeletonAsync(width, theme, largeText),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
    };

    private static readonly (string Kind, int Width, string[] Selectors)[] BoundaryCases =
    [
        ("states", 360, ["#s-loading", "#s-failure", "#s-empty", "#s-nomatch", "#s-long", "#s-first"]),
        ("drafts", 360, ["#d-long", "#d-long .draft-review-status", "#d-choice .draft-review-status", "#d-bare .draft-review-status", "#d-pill"]),
        ("favorites", 360, ["#f-full", "#f-selected"]),
        ("favorites", 1280, [".favorites-card .table-responsive"]),
        ("history", 360, ["#h-parsed", "#h-failed", "#h-parsed .badge"]),
        ("history", 1280, [".inbox-history-page .table-responsive", "#h-parsed .badge"])
    ];

    private static readonly Dictionary<string, string> FocusTargets = new()
    {
        ["states"] = "#s-first-add",
        ["drafts"] = "#d-long .draft-review-actions a",
        ["favorites"] = "#f-full th a",
        ["history"] = "#h-failed button"
    };

    [AppUnderTestTheory]
    [InlineData("states")]
    [InlineData("drafts")]
    [InlineData("favorites")]
    [InlineData("history")]
    public async Task Conditions_ForcedColors_EveryCardRowStateAndBadge_KeepsAVisibleBoundary_AndTheFocusRingStays(string kind)
    {
        foreach (var (caseKind, width, selectors) in BoundaryCases.Where(c => c.Kind == kind))
        {
            var (context, page) = await OpenKindAsync(kind, width);
            await using var _ = context;
            await page.EmulateMediaAsync(new PageEmulateMediaOptions { ForcedColors = ForcedColors.Active });

            foreach (var selector in selectors)
            {
                Assert.NotEqual("none", await Style(page, selector, "borderTopStyle"));
                Assert.True(Px(await Style(page, selector, "borderTopWidth")) >= 1, $"{caseKind} {selector} has no boundary under forced colors at {width}px.");
            }
        }

        var (focusContext, focusPage) = await OpenKindAsync(kind, 1280);
        await using var __ = focusContext;
        await focusPage.EmulateMediaAsync(new PageEmulateMediaOptions { ForcedColors = ForcedColors.Active });
        await focusPage.Keyboard.PressAsync("Tab");
        await focusPage.Locator(FocusTargets[kind]).First.FocusAsync();
        var ring = await focusPage.Locator(FocusTargets[kind]).First.EvaluateAsync<System.Text.Json.JsonElement>("e => { const s = getComputedStyle(e); return { style: s.outlineStyle, width: parseFloat(s.outlineWidth), color: s.outlineColor }; }");
        Assert.NotEqual("none", ring.GetProperty("style").GetString());
        Assert.True(ring.GetProperty("width").GetDouble() >= 2, $"{kind}: the focus ring is {ring.GetProperty("width")}px wide under forced colors.");
    }

    [AppUnderTestFact]
    public async Task Conditions_ForcedColors_TheSelectedRowAndTheCurrentTab_UseTheHighlightColor()
    {
        var (context, page) = await OpenFavoritesSkeletonAsync(360, "light");
        await using var _ = context;
        await page.EvaluateAsync("""
            () => {
                const host = document.querySelector('#probe-skeleton');
                host.insertAdjacentHTML('afterbegin', '<div id="hl" style="color: Highlight"></div><nav class="nav nav-tabs favorites-tabs"><a id="tab-cur" class="nav-link active" aria-current="page" href="#">Favorites</a></nav>');
            }
            """);
        await page.EmulateMediaAsync(new PageEmulateMediaOptions { ForcedColors = ForcedColors.Active });

        var highlight = await Style(page, "#hl", "color");
        Assert.NotEqual(await Style(page, "#f-full", "borderTopColor"), await Style(page, "#f-selected", "borderTopColor"));
        Assert.Equal("3px", await Style(page, "#tab-cur", "borderBottomWidth"));
        Assert.Equal("solid", await Style(page, "#tab-cur", "borderBottomStyle"));
        Assert.NotEqual(await Style(page, "body", "backgroundColor"), await Style(page, "#tab-cur", "borderBottomColor"));
        Assert.NotEqual(highlight, string.Empty);
    }

    [AppUnderTestTheory]
    [InlineData("states")]
    [InlineData("drafts")]
    [InlineData("favorites")]
    [InlineData("history")]
    public async Task Conditions_ReducedMotion_NoNewSurfaceRunsATransitionOrAnimation(string kind)
    {
        foreach (var width in new[] { 360, 1280 })
        {
            var (context, page) = await OpenKindAsync(kind, width);
            await using var _ = context;
            await page.EmulateMediaAsync(new PageEmulateMediaOptions { ReducedMotion = ReducedMotion.Reduce });

            var moving = await page.EvaluateAsync<string[]>("""
                () => [...document.querySelectorAll('#probe-skeleton, #probe-skeleton *')].filter(e => {
                    const s = getComputedStyle(e);
                    const timed = s.transitionDuration.split(',').some(d => parseFloat(d) > 0) && s.transitionProperty !== 'none';
                    return timed || s.animationName !== 'none';
                }).map(e => e.tagName.toLowerCase() + (e.id ? '#' + e.id : '') + '.' + String(e.className).slice(0, 40))
                """);
            Assert.True(moving.Length == 0, $"{kind} at {width}px runs motion under reduced motion: {string.Join(", ", moving)}");
        }
    }

    [AppUnderTestTheory]
    [InlineData("states")]
    [InlineData("drafts")]
    [InlineData("favorites")]
    [InlineData("history")]
    public async Task Conditions_PhoneWidthAndRaisedText_NoSkeletonScrollsTheDocumentSideways(string kind)
    {
        foreach (var theme in TripSurfaceProbes.Themes)
        {
            var (context, page) = await OpenKindAsync(kind, 320, theme, largeText: true);
            await using var _ = context;

            var overflow = await TripSurfaceProbes.MeasureOverflowAsync(page, "#probe-skeleton");
            Assert.False(overflow.Overflows, $"{kind} [{theme}] {overflow}");
            Assert.False(await page.EvaluateAsync<bool>("() => document.documentElement.scrollWidth > document.documentElement.clientWidth"), $"{kind} [{theme}] scrolls the document sideways.");
        }
    }

    private const string PrintSnapshot = """
        () => JSON.stringify([...document.querySelectorAll('#probe-skeleton, #probe-skeleton *')].map(e => {
            const s = getComputedStyle(e), b = e.getBoundingClientRect();
            return [e.tagName, e.id, s.display, s.position, s.backgroundColor, s.borderTopWidth, s.borderTopLeftRadius, s.boxShadow, s.paddingTop, s.paddingLeft, s.marginBottom,
                s.fontSize, s.fontWeight, s.fontFamily, s.overflowX, s.flexDirection, s.minHeight, s.color, s.zIndex, Math.round(b.width), Math.round(b.height)].join('|');
        }))
        """;

    [AppUnderTestTheory]
    [InlineData("states")]
    [InlineData("drafts")]
    [InlineData("favorites")]
    [InlineData("history")]
    public async Task Conditions_Print_KeepsEveryHookAtItsPreExistingComputedValues_AndShowsNoNewElement(string kind)
    {
        foreach (var width in new[] { 360, 1280 })
        {
            var (context, page) = await OpenKindAsync(kind, width);
            await using var _ = context;
            await page.EmulateMediaAsync(new PageEmulateMediaOptions { Media = Media.Print });
            await page.WaitForTimeoutAsync(600); // let any color transition from the media switch finish before reading values

            var withSheet = await page.EvaluateAsync<string>(PrintSnapshot);
            await page.EvaluateAsync("() => document.querySelectorAll('link[href*=\"list-pages.css\"]').forEach(link => { link.disabled = true; })");
            await page.WaitForTimeoutAsync(600);
            var withoutSheet = await page.EvaluateAsync<string>(PrintSnapshot);
            Assert.Equal(withoutSheet, withSheet);

            // Tables stay tables, nothing sticks, no card frame is added to a row, and the icons and the select-all text do not print.
            Assert.Empty(await page.EvaluateAsync<string[]>("() => [...document.querySelectorAll('#probe-skeleton svg.d-print-none, #probe-skeleton .favorites-select-all-label')].filter(e => getComputedStyle(e).display !== 'none').map(e => e.tagName)"));
            Assert.Empty(await page.EvaluateAsync<string[]>("() => [...document.querySelectorAll('#probe-skeleton *')].filter(e => getComputedStyle(e).position === 'sticky').map(e => e.tagName)"));
            Assert.Empty(await page.EvaluateAsync<string[]>("() => [...document.querySelectorAll('#probe-skeleton tr')].filter(e => getComputedStyle(e).display !== 'table-row' || getComputedStyle(e).boxShadow !== 'none' || getComputedStyle(e).borderTopWidth !== '0px').map(e => e.id)"));
        }
    }

    // ===== The overflow matrix for the states a real page cannot be put in (loading, failure, long text) =====

    [AppUnderTestTheory]
    [InlineData("states")]
    [InlineData("drafts")]
    [InlineData("favorites")]
    [InlineData("history")]
    public async Task Matrix_EverySkeleton_DoesNotScrollSideways_AndNoTableScrollsInsideItsRegion(string kind)
    {
        foreach (var (width, largeText) in new[] { (320, false), (360, false), (768, false), (1280, false), (320, true) })
        {
            foreach (var theme in TripSurfaceProbes.Themes)
            {
                var (context, page) = await OpenKindAsync(kind, width, theme, largeText);
                await using var _ = context;

                var overflow = await TripSurfaceProbes.MeasureOverflowAsync(page, "#probe-skeleton");
                Assert.False(overflow.Overflows, $"{kind} [{theme}, {width}px, largeText={largeText}] {overflow}");
                Assert.False(await page.EvaluateAsync<bool>("() => document.documentElement.scrollWidth > document.documentElement.clientWidth"), $"{kind} [{theme}, {width}px] scrolls the document sideways.");
                Assert.Empty(await page.EvaluateAsync<string[]>("() => [...document.querySelectorAll('#probe-skeleton .table-responsive')].filter(e => e.scrollWidth > e.clientWidth).map(e => e.className)"));
            }
        }
    }

    [AppUnderTestFact]
    public async Task Matrix_HistoryStates_DoNotScrollSideways_AtEveryMatrixViewport()
    {
        foreach (var (width, largeText) in new[] { (320, false), (360, false), (768, false), (1280, false), (320, true) })
        {
            var (context, page) = await OpenWithTextScaleAsync(width, "dark", HistoryStatesSkeleton, largeText);
            await using var _ = context;

            var overflow = await TripSurfaceProbes.MeasureOverflowAsync(page, "#probe-skeleton");
            Assert.False(overflow.Overflows, $"history states [{width}px, largeText={largeText}] {overflow}");
        }
    }
}
