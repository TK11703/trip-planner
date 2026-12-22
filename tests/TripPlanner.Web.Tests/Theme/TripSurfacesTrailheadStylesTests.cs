using System.Text.RegularExpressions;
using Xunit;

namespace TripPlanner.Web.Tests.Theme;

/// <summary>Guards the Trailhead trip surface rules (feature 049): Trips list, table, timeline, map, Overview, and conditions.</summary>
public class TripSurfacesTrailheadStylesTests
{
    private static readonly string SurfacesCss = WebAssets.Css("trip-surfaces.css");
    private static readonly string AppCss = WebAssets.Css("app.css");
    private static readonly string ComponentsCss = WebAssets.Css("components.css");

    private static string Scoped(params string[] relative) =>
        File.ReadAllText(Path.Combine([WebAssets.WebRoot, .. relative]));

    private static string Normalize(string css) => css.Replace("\r\n", "\n");

    /// <summary>The body of the first rule whose selector list ends with the selector, in the given css.</summary>
    private static string RuleBody(string css, string selector)
    {
        var match = Regex.Match(css, @"(?:^|[},])\s*" + Regex.Escape(selector) + @"\s*\{(?<body>[^}]*)\}", RegexOptions.Multiline);
        Assert.True(match.Success, $"No rule for {selector}.");
        return match.Groups["body"].Value;
    }

    /// <summary>The text inside the first block that starts with the given at-rule prelude (balanced braces).</summary>
    private static string Block(string css, string prelude)
    {
        var start = css.IndexOf(prelude, StringComparison.Ordinal);
        Assert.True(start >= 0, $"No block '{prelude}'.");
        var open = css.IndexOf('{', start);
        var depth = 0;
        for (var i = open; i < css.Length; i++)
        {
            if (css[i] == '{')
            {
                depth++;
            }
            else if (css[i] == '}' && --depth == 0)
            {
                return css[(open + 1)..i];
            }
        }

        throw new InvalidOperationException($"Unbalanced block '{prelude}'.");
    }

    // ===== Trips list (FR-036) =====

    [Fact]
    public void TripsList_ScopeSwitchWrapsAndItsLinksCanShrink()
    {
        var css = Normalize(Scoped("Components", "Pages", "Trips", "TripsIndex.razor.css"));

        Assert.Contains("flex-wrap: wrap;", RuleBody(css, ".trips-scope-switch"));
        var link = RuleBody(css, ".trips-scope-switch .btn");
        Assert.Contains("min-width: 0;", link);
        Assert.Contains("overflow-wrap: anywhere;", link);
        Assert.DoesNotContain("padding-inline: 1.25rem", link);
        Assert.Contains("padding-inline: 1.25rem;", Block(css, "@media (min-width: 576px)"));
        Assert.Contains("min-height: 2.75rem;", link);

        var phone = Block(css, "@media (max-width: 575.98px)");
        Assert.Contains("flex: 1 1 8rem;", phone);
        Assert.Contains("width: 100%;", phone);
    }

    [Fact]
    public void TripsList_BadgesWrapInsideTheCard_AndTheCardTextRulesAreUnchanged()
    {
        var badge = RuleBody(ComponentsCss, ".trip-card .badge");
        Assert.Contains("white-space: normal;", badge);
        Assert.Contains("overflow-wrap: anywhere;", badge);
        Assert.Contains("min-width: 0;", RuleBody(ComponentsCss, ".trip-card .flex-wrap"));

        Assert.Contains("text-overflow: ellipsis;", RuleBody(AppCss, ".trip-card-name"));
        Assert.Contains("-webkit-line-clamp: 2;", RuleBody(AppCss, ".trip-card-description"));
    }

    // ===== Itinerary table (US3) =====

    private const string Grouped = ".tp-itinerary-grouped";

    [Fact]
    public void Table_HasNoZebraStriping_AndHoverAndFocusWithinUseTheHoverToken()
    {
        var app = Normalize(AppCss);
        Assert.DoesNotContain("nth-child(odd)", app[app.IndexOf(Grouped + " .tp-itinerary-leg-card", StringComparison.Ordinal)..app.IndexOf("/* ===== Printable trip view", StringComparison.Ordinal)]);
        Assert.Matches(@"\.tp-itinerary-grouped \.tp-itinerary-item \{\s*background: var\(--tp-surface-raised\);\s*\}", app);

        var hover = Regex.Match(app, @"\.tp-itinerary-grouped \.tp-itinerary-item:hover,\s*\.tp-itinerary-grouped \.tp-itinerary-item:focus-within\s*\{(?<body>[^}]*)\}");
        Assert.True(hover.Success);
        Assert.Contains("background: var(--tp-hover);", hover.Groups["body"].Value);
    }

    [Fact]
    public void Table_HeaderIsSentenceCaseSemibold_WithSoftDividersAndAiryCells()
    {
        var header = RuleBody(AppCss, Grouped + " .tp-itinerary-table thead th");
        Assert.Contains("font-size: var(--tp-text-sm);", header);
        Assert.Contains("font-weight: var(--tp-weight-semibold);", header);
        Assert.Contains("padding: var(--tp-space-3) var(--tp-space-2);", header);
        Assert.DoesNotContain("uppercase", header);
        Assert.DoesNotContain("letter-spacing: .", header);

        var cell = RuleBody(AppCss, Grouped + " .tp-itinerary-table td");
        Assert.Contains("padding: var(--tp-space-3) var(--tp-space-2);", cell);
        Assert.Contains("border-bottom: 1px solid var(--tp-border);", cell);
        Assert.Contains("vertical-align: top;", cell);
        Assert.Contains("padding-inline: var(--tp-space-3);", Block(Normalize(AppCss), "@container (min-width: 56rem)"));
        Assert.Matches(@"@media \(min-width: 768px\) \{\s*\.tp-itinerary-grouped \.tp-itinerary-item \{ height: 3rem; \}", Normalize(AppCss));
    }

    [Fact]
    public void Table_ColumnSharesSumToOneHundred_AndNumbersUseTabularFigures()
    {
        var shares = new[] { "title", "location", "start", "end", "confirmation", "cost" }
            .Select(column => Regex.Match(AppCss, @"\.tp-column-" + column + @"\b[^{]*\{\s*width:\s*(?<w>\d+)%").Groups["w"].Value)
            .Select(int.Parse)
            .ToArray();
        Assert.Equal([22, 18, 15, 15, 17, 13], shares);
        Assert.Equal(100, shares.Sum());

        var app = Normalize(AppCss);
        var numerals = Regex.Match(app, @"(?<selectors>[^{}]*\.tp-itinerary-grouped \.tp-itinerary-leg-confirmation)\s*\{\s*font-variant-numeric: tabular-nums;");
        Assert.True(numerals.Success);
        foreach (var column in new[] { "td:nth-child(3)", "td:nth-child(4)", "td:nth-child(6)" })
        {
            Assert.Contains(column, numerals.Groups["selectors"].Value);
        }
    }

    [Fact]
    public void Table_IsAtLeast43remWide_FromTheTabletBreakpoint()
    {
        var wide = Block(Normalize(SurfacesCss), "@media (min-width: 768px)");
        Assert.Contains("min-width: 43rem;", wide);
        Assert.DoesNotContain("64rem", SurfacesCss);
    }

    [Fact]
    public void StackedTable_IsAScreenOnlyCardList_WithBothCaptionDeclarationsAndFortyFourPixelTargets()
    {
        var css = Normalize(SurfacesCss);
        var stackedStart = css.IndexOf("@media screen and (max-width: 767.98px) {", StringComparison.Ordinal);
        Assert.True(stackedStart >= 0);
        var stacked = Block(css, "@media screen and (max-width: 767.98px) {");

        var blocks = Regex.Match(stacked, @"(?<selectors>[^{}]*)\{\s*display: block;\s*min-width: 0;");
        Assert.True(blocks.Success);
        foreach (var element in new[] { ".tp-itinerary-table,", ".tp-itinerary-table tbody tr,", ".tp-itinerary-table tbody tr > td" })
        {
            Assert.Contains(element, blocks.Groups["selectors"].Value);
        }

        var caption = RuleBody(stacked, ".tp-itinerary-table-region.tp-itinerary-grouped .tp-itinerary-table tbody tr > td[data-label]:not(:first-child)::before");
        Assert.True(caption.IndexOf("content: attr(data-label);", StringComparison.Ordinal) < caption.IndexOf("content: attr(data-label) / \"\";", StringComparison.Ordinal));
        Assert.DoesNotContain("td:first-child::before", stacked);

        Assert.Contains("clip-path: inset(50%);", RuleBody(stacked, ".tp-itinerary-table-region.tp-itinerary-grouped .tp-itinerary-table thead"));
        Assert.DoesNotMatch(@":empty\s*\{[^}]*display:\s*none", stacked);

        var targets = Regex.Match(stacked, @"(?<selectors>[^{}]*\.tp-itinerary-assign \.btn)\s*\{\s*min-height: var\(--tp-target-min\);");
        Assert.True(targets.Success);
        foreach (var name in new[] { ".tp-itinerary-title-action", ".tp-itinerary-row-add", ".tp-itinerary-leg-toggle", ".tp-itinerary-assign .form-select" })
        {
            Assert.Contains(name, targets.Groups["selectors"].Value);
        }

        Assert.Contains("min-width: var(--tp-target-min);", RuleBody(stacked, ".tp-itinerary-table-region.tp-itinerary-grouped .tp-itinerary-row-add"));
        Assert.Contains("CanvasText", css[css.IndexOf("(forced-colors: active)", stackedStart, StringComparison.Ordinal)..]);
    }

    // ===== Timeline (US4) =====

    [Fact]
    public void TimelineChip_HasATokenBoundary_AndHoverAndFocusUseBorderAndAnInsetRingWithNoFilter()
    {
        var css = Normalize(SurfacesCss);
        var chip = Regex.Match(css, @"\.ttl-item\s*\{(?<body>[^}]*)\}").Groups["body"].Value;
        Assert.Contains("border: 1px solid var(--tp-muted);", chip);
        Assert.Contains("border-inline-start: 4px solid var(--tp-item", chip);

        Assert.Contains("border-color: var(--tp-text);", RuleBody(css, ".ttl-item:hover"));
        var focus = RuleBody(css, ".ttl-item:focus-visible");
        Assert.Contains("border-color: var(--tp-text);", focus);
        Assert.Contains("outline: var(--tp-focus-width) solid var(--tp-focus);", focus);
        Assert.Contains("outline-offset: calc(-1 * var(--tp-focus-width));", focus);

        Assert.Single(Regex.Matches(css, @"\bfilter:"));
        Assert.DoesNotContain("filter", chip);
        Assert.DoesNotContain("filter", RuleBody(css, ".ttl-item:hover"));
    }

    [Fact]
    public void Timeline_GeometryVariablesAreOnlyDeclaredInAppCss_AndTheLabelColumnIs168pxOnPhones()
    {
        Assert.DoesNotMatch(@"--ttl-[a-z-]+\s*:", SurfacesCss);
        Assert.DoesNotContain(".ttl-item {", AppCss);

        var app = Normalize(AppCss);
        Assert.Contains("--ttl-slot-w: 26px;", app);
        Assert.Contains("--ttl-item-h: 1.6rem;", app);
        Assert.Contains("--ttl-label-w: 220px;", app);
        Assert.Contains("--ttl-line-day: var(--tp-border-strong);", app);
        Assert.Matches(@"@media \(max-width: 576px\) \{\s*\.ttl \{ --ttl-label-w: 168px; \}", app);

        Assert.DoesNotContain("--ttl-label-w:", Scoped("Components", "Timeline", "TripTimeline.razor"));
        Assert.Contains("grid-template-columns: var(--ttl-label-w)", Scoped("Components", "Timeline", "TripTimeline.razor"));
        Assert.DoesNotContain("LabelWidthPx", Scoped("Components", "Timeline", "TripTimeline.razor"));
    }

    [Fact]
    public void Timeline_HourLinesAreSofterThanDayLines_AndTheDayHeaderIsStrongerThanTheHourLabels()
    {
        var app = Normalize(AppCss);
        Assert.Contains("border-right: 1px solid var(--ttl-line);", RuleBody(app, ".ttl-hour"));
        Assert.Contains("border-right: 2px solid var(--ttl-line-day);", RuleBody(app, ".ttl-day"));
        Assert.Contains("border-right-color: var(--ttl-line-day);", RuleBody(app, ".ttl-lane-hour-dayend"));
        Assert.Contains("border-right: 1px solid var(--ttl-line);", RuleBody(app, ".ttl-lane-hour"));

        var day = RuleBody(app, ".ttl-day");
        Assert.Contains("font-weight: var(--tp-weight-bold);", day);
        Assert.Contains("font-size: var(--tp-text-sm);", day);
        var hour = RuleBody(app, ".ttl-hour");
        Assert.Contains("font-weight: var(--tp-weight-regular);", hour);
        Assert.Contains("font-size: var(--tp-text-xs);", hour);

        var icon = RuleBody(app, ".ttl-item-type-icon");
        Assert.DoesNotContain("opacity", icon);
        Assert.Matches(@"@media \(max-width: 767\.98px\) \{\s*\.ttl-leg-add \{ min-height: var\(--tp-target-min\); \}", app);
    }

    [Fact]
    public void TodayMarker_IsAPillWithAShape_HiddenInPrint_AndHasAForcedColorsRule()
    {
        var css = Normalize(SurfacesCss);
        var pill = RuleBody(css, ".ttl-today");
        Assert.Contains("background: var(--tp-primary);", pill);
        Assert.Contains("color: var(--tp-on-primary);", pill);
        Assert.Contains("content: \"\";", RuleBody(css, ".ttl-today::before"));
        Assert.Contains("background: var(--tp-primary-soft);", RuleBody(css, ".ttl-day[aria-current=\"date\"]"));
        Assert.Contains("display: none;", Block(css, "@media print"));
        var forced = Block(css, "@media (forced-colors: active)");
        Assert.Contains("forced-color-adjust: none;", forced);
        Assert.Contains("Highlight", forced);
    }

    // ===== Map (US5) =====

    private static string TripMapScript => File.ReadAllText(Path.Combine(WebAssets.WebRoot, "wwwroot", "js", "tripMap.js"));

    [Fact]
    public void Map_FrameUsesTokens_AndTheLeafletContainerHasItsOwnStackingContext()
    {
        var css = Normalize(SurfacesCss);
        Assert.Contains("isolation: isolate;", RuleBody(css, ".leaflet-container"));
        Assert.DoesNotContain("z-index", RuleBody(css, ".leaflet-container"));

        var frame = RuleBody(Normalize(AppCss), ".tp-map-canvas");
        Assert.Contains("border: 1px solid var(--tp-border);", frame);
        Assert.Contains("border-radius: var(--tp-radius-md);", frame);
        Assert.DoesNotContain("--bs-border-color", frame);
        Assert.Contains("min-height: 320px;", frame);
    }

    [Fact]
    public void Map_HeightsFitThePhoneAndTheDesktop_AndReadTheBottomBarOffset()
    {
        var css = Normalize(SurfacesCss);
        var phone = Block(css, "@media (max-width: 767.98px) {\n    .tp-map-canvas.tp-trip-map");
        Assert.Contains("height: clamp(20rem, 65vh, calc(100vh - var(--tp-bottom-nav-offset)));", phone);
        Assert.Contains("height: clamp(20rem, 65dvh, calc(100dvh - var(--tp-bottom-nav-offset)));", phone);
        Assert.True(phone.IndexOf("65vh", StringComparison.Ordinal) < phone.IndexOf("65dvh", StringComparison.Ordinal), "The dvh line must follow the vh fallback.");

        var desktop = Block(css, "@media (min-width: 768px) {\n    .tp-map-canvas.tp-trip-map");
        Assert.Contains("height: clamp(30rem, 70vh, 60rem);", desktop);
        Assert.DoesNotContain("--tp-bottom-nav-offset:", css);
    }

    [Fact]
    public void Map_ControlsAndPopupCloseAreFortyFourPixelsOnPhones_WithAVisibleFocusRing()
    {
        var css = Normalize(SurfacesCss);
        var phone = Block(css, "@media (max-width: 767.98px) {\n    .leaflet-container .leaflet-bar a");
        Assert.Contains("width: var(--tp-target-min);", RuleBody(phone, ".leaflet-container .leaflet-bar a"));
        Assert.Contains("width: var(--tp-target-min);", RuleBody(phone, ".leaflet-container a.leaflet-popup-close-button"));
        Assert.Contains("margin-inline-end: 3rem;", RuleBody(phone, ".leaflet-container .leaflet-popup-content"));
        Assert.Contains("min-height: var(--tp-target-min);", RuleBody(phone, ".leaflet-container .tp-map-popup a"));

        var focus = Regex.Match(css, @"\.leaflet-container \.leaflet-bar a:focus-visible,[^{]*\{(?<body>[^}]*)\}").Groups["body"].Value;
        Assert.Contains("outline: var(--tp-focus-width) solid var(--tp-focus);", focus);
        Assert.Contains("outline-offset: calc(-1 * var(--tp-focus-width));", focus);

        var content = RuleBody(css, ".leaflet-container .leaflet-popup-content");
        Assert.Contains("max-width: min(18.75rem, calc(100vw - 6rem));", content);
        Assert.Contains("font-size: var(--tp-text-sm);", content);
    }

    [Fact]
    public void Map_MarkerIsDrawnFromTokens_AndTheTileFilterStaysOnTheTilePaneOnly()
    {
        var css = Normalize(SurfacesCss);
        var pin = RuleBody(css, ".tp-map-pin");
        Assert.Contains("background: var(--tp-primary);", pin);
        Assert.Contains("border: 3px solid var(--tp-surface-raised);", pin);
        Assert.Contains("box-shadow: var(--tp-shadow-1);", pin);
        Assert.Contains("background: var(--tp-on-primary);", RuleBody(css, ".tp-map-pin::after"));
        Assert.Contains("outline: var(--tp-focus-width) solid var(--tp-focus);", RuleBody(css, ".tp-map-marker:focus-visible"));

        var forced = Block(css, "@media (forced-colors: active) {\n    .tp-map-pin");
        Assert.Contains("Highlight", forced);
        Assert.Contains("CanvasText", forced);

        var filters = Regex.Matches(css, @"(?<selector>[^{}]+)\{[^}]*\bfilter:");
        var selector = Assert.Single(filters).Groups["selector"].Value.Trim();
        Assert.EndsWith(".leaflet-container .leaflet-tile-pane", selector);
    }

    [Fact]
    public void TripMapScript_DrawsTheMarkerFromAConstantString_KeepsItsName_AndAddsNoKeyHandling()
    {
        var script = TripMapScript;
        Assert.Contains("L.divIcon(", script, StringComparison.Ordinal);
        Assert.Contains("html: '<span class=\"tp-map-pin\"></span>'", script, StringComparison.Ordinal);
        Assert.Contains("setAttribute('aria-label', 'Marker')", script, StringComparison.Ordinal);
        Assert.DoesNotContain("innerHTML", script, StringComparison.Ordinal);
        Assert.DoesNotContain("keydown", script, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("keypress", script, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("keyup", script, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("' '", script, StringComparison.Ordinal);
        Assert.Contains("heading.textContent = point.title;", script, StringComparison.Ordinal);
        Assert.Contains("sub.textContent = point.location;", script, StringComparison.Ordinal);
    }

    // ===== Overview (US2) =====

    [Fact]
    public void Heading_WrapModifierClampsTheTitleToTwoLines_AtTheSameSizeAsEveryPageHeading()
    {
        var css = Normalize(Scoped("Components", "Shared", "EntryPageHeading.razor.css"));
        var title = RuleBody(css, ".entry-page-heading-wrap h1");
        Assert.Contains("-webkit-line-clamp: 2;", title);
        Assert.Contains("line-clamp: 2;", title);
        Assert.DoesNotContain("font-size", title); // inherits the shared heading size so every page band matches
        Assert.Contains("white-space: normal;", title);
        Assert.Contains("overflow-wrap: anywhere;", title);
        Assert.DoesNotContain("@media (min-width: 768px) {\n    .entry-page-heading-wrap h1", css);
    }

    [Fact]
    public void Heading_OnAPhone_HidesTheBreadcrumb_ShowsABackLink_AndDropsTheHamburgerPadding()
    {
        var breadcrumb = Normalize(Scoped("Components", "Shared", "EntryBreadcrumb.razor.css"));
        Assert.Contains("display: none;", Block(breadcrumb, "@media screen and (max-width: 767.98px) {\n    .entry-breadcrumb"));

        var heading = Normalize(Scoped("Components", "Shared", "EntryPageHeading.razor.css"));
        var phone = Block(heading, "@media (max-width: 767.98px) {\n    .entry-page-heading {");
        Assert.Contains("padding-inline-start: 0;", phone);
        Assert.Contains("padding-inline-start: var(--app-content-gutter, 1.25rem);", phone);
        Assert.Contains("display: inline-flex;", phone);
        Assert.True(
            heading.IndexOf("@media (max-width: 991.98px)", StringComparison.Ordinal) < heading.IndexOf("@media (max-width: 767.98px)", StringComparison.Ordinal),
            "The phone rule must follow the 3.75rem hamburger padding rule so it overrides it.");
    }

    [Fact]
    public void Strip_IsStickyAndHiddenUntilTheHeadingScrollsAway_AndHasItsOwnBackground()
    {
        var css = Normalize(Scoped("Components", "Shared", "EntryPageHeading.razor.css"));
        var strip = RuleBody(css, ".entry-page-strip");
        Assert.Contains("position: sticky;", strip);
        Assert.Contains("top: 0;", strip);
        Assert.Contains("z-index: var(--tp-z-topbar);", strip);
        Assert.Contains("visibility: hidden;", strip);
        Assert.Contains("calc(-1 * var(--app-strip-height, 2.75rem))", strip); // takes no layout space
        Assert.Contains("background: var(--entry-strip-bg);", strip);
        // A tint of the primary over the raised surface, so it never matches the sidebar (--tp-surface).
        Assert.Matches(@"--entry-strip-bg:\s*light-dark\(\s*color-mix\(in srgb, var\(--tp-primary\) \d+%, var\(--tp-surface-raised\)\),\s*color-mix\(in srgb, var\(--tp-primary\) \d+%, var\(--tp-surface-raised\)\)\);", strip);
        Assert.Contains("visibility: visible;", RuleBody(css, "html[data-header-strip=\"on\"] .entry-page-strip"));
        Assert.Contains("transition: none;", Block(css, "@media (prefers-reduced-motion: reduce) {\n    .entry-page-strip"));
        Assert.Contains("display: none;", Block(css, "@media print {\n    .entry-page-strip"));
        Assert.Contains("background: Canvas;", Block(css, "@media (forced-colors: active) {\n    .entry-page-strip"));
        Assert.Contains("--app-strip-height: 2.75rem;", Normalize(Scoped("Components", "Layout", "MainLayout.razor.css")));
    }

    [Fact]
    public void StripScript_IsLoadedAndTogglesTheStateOnTheRoot()
    {
        var js = File.ReadAllText(Path.Combine(WebAssets.WebRoot, "wwwroot", "js", "headerStrip.js"));
        Assert.Contains("data-header-strip", js);
        Assert.Contains(".entry-page-heading", js);
        Assert.Contains("MutationObserver", js);
        Assert.Contains("js/headerStrip.js", File.ReadAllText(Path.Combine(WebAssets.WebRoot, "Components", "App.razor")));
    }

    [Fact]
    public void CountChips_UseTheSecondaryTokensAndAPillRadius_WithAForcedColorsBorder()
    {
        var css = Normalize(SurfacesCss);
        var chip = RuleBody(css, ".tp-count-chip");
        Assert.Contains("background: var(--tp-secondary-soft);", chip);
        Assert.Contains("color: var(--tp-secondary);", chip);
        Assert.Contains("border-radius: var(--tp-radius-pill);", chip);
        Assert.Contains("font-weight: var(--tp-weight-semibold);", chip);
        Assert.Contains("border: 1px solid CanvasText;", Block(css, "@media (forced-colors: active) {\n    .tp-count-chip"));
        Assert.Contains("color: var(--tp-secondary);", RuleBody(css, ".trip-travel-dates"));
    }

    [Fact]
    public void ActiveTab_HasAnInsetEdgeInThePrimaryColor_AndCardSpacingIsAiry()
    {
        var css = Normalize(SurfacesCss);
        Assert.Contains("box-shadow: inset 0 -3px 0 var(--tp-primary);", RuleBody(css, "nav.trip-detail-tabs .nav-link[aria-current=\"page\"]"));
        Assert.Contains("padding: var(--tp-space-4);", RuleBody(css, ".trip-overview .card-body"));
        Assert.Contains("padding: var(--tp-space-5);", Block(css, "@media (min-width: 768px) {\n    .trip-overview .card-body"));
        Assert.DoesNotContain("accent", css[css.IndexOf("/* ===== Trip Overview", StringComparison.Ordinal)..], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void TripDetailsScopedCss_HasTouchSizedToolbarsOnPhones_AndNoRawColors()
    {
        var css = Normalize(Scoped("Components", "Pages", "Trips", "TripDetails.razor.css"));
        var phone = Block(css, "@media (max-width: 767.98px)");
        Assert.Contains("min-height: var(--tp-target-min);", phone);
        Assert.Contains("flex-wrap: wrap;", RuleBody(css, ".trip-counts"));
        Assert.Contains("min-width: 0;", RuleBody(css, ".trip-summary-card .row > *"));
        Assert.DoesNotMatch(@"#[0-9A-Fa-f]{3,8}\b|rgba?\(|hsla?\(", css);
    }

    // ===== Conditions: forced colors, reduced motion, print, and the review gates (FR-040 to FR-043) =====

    private static readonly string[] SystemColors = ["CanvasText", "Canvas", "Highlight", "HighlightText", "ButtonText", "ButtonFace", "LinkText", "GrayText"];

    /// <summary>Every top-level block in the css whose at-rule prelude contains the text.</summary>
    private static List<(string Prelude, string Body)> AtRuleBlocks(string css, string preludeContains)
    {
        var result = new List<(string, string)>();
        var index = 0;
        while ((index = css.IndexOf("@media", index, StringComparison.Ordinal)) >= 0)
        {
            var open = css.IndexOf('{', index);
            var prelude = css[index..open].Trim();
            var body = Block(css[index..], prelude);
            if (prelude.Contains(preludeContains, StringComparison.Ordinal))
            {
                result.Add((prelude, body));
            }

            index = open + body.Length + 1;
        }

        return result;
    }

    [Fact]
    public void EveryNewSurface_HasAForcedColorsRule_ThatUsesSystemColorsOnly()
    {
        var css = Normalize(SurfacesCss);
        var blocks = AtRuleBlocks(css, "forced-colors: active");
        var all = string.Join("\n", blocks.Select(b => b.Body));

        foreach (var selector in new[] { ".ttl-item", ".ttl-leg-band", ".ttl-today", ".tp-map-pin", ".tp-map-canvas", ".leaflet-container .leaflet-bar", ".leaflet-container .leaflet-popup-content-wrapper", ".tp-count-chip", "nav.trip-detail-tabs .nav-link[aria-current=\"page\"]", "tbody tr" })
        {
            Assert.Contains(selector, all);
        }

        foreach (var (prelude, body) in blocks)
        {
            foreach (Match declaration in Regex.Matches(body, @"(?<prop>(?:border(?:-bottom)?|background|color|outline))\s*:\s*(?<value>[^;]+);"))
            {
                var value = declaration.Groups["value"].Value;
                Assert.DoesNotContain("var(", value);
                Assert.True(
                    SystemColors.Any(c => value.Contains(c, StringComparison.Ordinal)) || value.Contains("none", StringComparison.Ordinal),
                    $"{prelude}: '{declaration.Value}' must use system colors.");
            }
        }
    }

    [Fact]
    public void NewSurfaces_AddNoTransitionOrAnimation_OutsideTheReducedMotionGate()
    {
        var css = Normalize(SurfacesCss);
        var withoutGate = css;
        foreach (var (_, body) in AtRuleBlocks(css, "prefers-reduced-motion: no-preference"))
        {
            withoutGate = withoutGate.Replace(body, string.Empty, StringComparison.Ordinal);
        }

        Assert.DoesNotMatch(@"\b(?:transition|animation)\b", withoutGate);
        foreach (Match transition in Regex.Matches(css, @"transition[^;]*;"))
        {
            Assert.Contains("--tp-duration-", transition.Value);
        }

        Assert.DoesNotContain("transition", TripMapScript);
        Assert.DoesNotContain("animation", TripMapScript);
    }

    [Fact]
    public void TableRules_AreScopedToTheGroupedTable_TheStackedBlockIsScreenOnly_AndPrintDropsTheNewMarkup()
    {
        var css = Normalize(SurfacesCss);
        var stacked = AtRuleBlocks(css, "screen and (max-width: 767.98px)").Single(b => !b.Prelude.Contains("forced-colors", StringComparison.Ordinal));
        var stackedRules = Regex.Replace(stacked.Body, @"/\*.*?\*/", string.Empty, RegexOptions.Singleline);
        foreach (Match selectors in Regex.Matches(stackedRules, @"(?:^|\})\s*(?<sel>[^{}]+)\{", RegexOptions.Multiline))
        {
            foreach (var selector in selectors.Groups["sel"].Value.Split(','))
            {
                Assert.Contains(".tp-itinerary-grouped", selector);
            }
        }

        Assert.Contains("display: none;", Block(css, "@media print"));

        var timeline = File.ReadAllText(Path.Combine(WebAssets.WebRoot, "Components", "Timeline", "TripTimeline.razor"));
        Assert.Contains("class=\"ttl-today d-print-none\"", timeline);
        var details = File.ReadAllText(Path.Combine(WebAssets.WebRoot, "Components", "Pages", "Trips", "TripDetails.razor"));
        Assert.Contains("class=\"trip-counts list-unstyled d-print-none\"", details);
    }

    [Fact]
    public void SurfaceAdditions_HaveNoImportantAndNoRawColors_AndTheStylesheetOrderIsUnchanged()
    {
        foreach (var (name, css) in new[] { ("trip-surfaces.css", SurfacesCss), ("components.css", ComponentsCss) })
        {
            Assert.False(css.Contains("!important", StringComparison.Ordinal), $"{name} must not use !important.");
            Assert.DoesNotMatch(@"#[0-9A-Fa-f]{3,8}\b|rgba?\(|hsla?\(", css);
        }

        Assert.DoesNotContain("!important", Normalize(Scoped("Components", "Shared", "EntryPageHeading.razor.css")));
        Assert.DoesNotMatch(@"#[0-9A-Fa-f]{3,8}\b|rgba?\(|hsla?\(", Scoped("Components", "Shared", "EntryPageHeading.razor.css"));
        Assert.DoesNotMatch(@"#[0-9A-Fa-f]{3,8}\b|rgba?\(|hsla?\(", Scoped("Components", "Pages", "Trips", "TripsIndex.razor.css"));
        Assert.DoesNotMatch(@"#[0-9A-Fa-f]{3,8}\b|rgba?\(|hsla?\(", TripMapScript);

        var app = File.ReadAllText(Path.Combine(WebAssets.WebRoot, "Components", "App.razor"));
        var order = new[] { "lib/bootstrap/dist/css/bootstrap.min.css", "lib/leaflet/leaflet.css", "css/tokens.css", "css/bootstrap-bridge.css", "css/base.css", "css/components.css", "css/trip-surfaces.css", "css/app.css", "TripPlanner.Web.styles.css" }
            .Select(href => app.IndexOf(href, StringComparison.Ordinal)).ToArray();
        Assert.All(order, i => Assert.True(i >= 0));
        Assert.Equal(order.OrderBy(i => i), order);
    }
}
