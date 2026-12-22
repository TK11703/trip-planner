using System.Text.RegularExpressions;

namespace TripPlanner.Web.Tests.Theme;

/// <summary>
/// The list-page stylesheet contract (feature 050): wiring, screen-only rules, tokens only, and the shared state pattern.
/// Like the other style tests they read the files and assert structure; later phases append their groups here.
/// </summary>
public sealed class ListPagesStylesTests
{
    internal static string ListPagesCss => WebAssets.Css("list-pages.css");

    private static string Strip(string css) => DashboardStylesTests.StripComments(css);

    internal static string Squash(string value) => Regex.Replace(value, @"\s+", " ").Trim();

    internal static IEnumerable<DashboardStylesTests.Rule> Rules => DashboardStylesTests.Parse(ListPagesCss);

    /// <summary>The body of the one rule whose selector list contains the selector (in the media query when one is named).</summary>
    internal static string Body(string selector, string? media = null)
    {
        var matches = Rules
            .Where(r => (media is null || r.Media.Contains(media, StringComparison.Ordinal))
                && r.Selector.Split(',').Select(s => s.Trim()).Contains(selector, StringComparer.Ordinal))
            .ToList();
        Assert.True(matches.Count >= 1, $"No rule for '{selector}'{(media is null ? string.Empty : " in " + media)}.");
        return Squash(string.Join(' ', matches.Select(m => m.Body)));
    }

    /// <summary>The header of every top-level block of the stylesheet, in order.</summary>
    internal static IReadOnlyList<string> TopLevelHeaders(string css)
    {
        var text = Strip(css);
        var headers = new List<string>();
        var depth = 0;
        var start = 0;
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == '{')
            {
                if (depth == 0)
                {
                    headers.Add(Squash(text[start..i]));
                }

                depth++;
            }
            else if (text[i] == '}')
            {
                depth--;
                if (depth == 0)
                {
                    start = i + 1;
                }
            }
        }

        return headers;
    }

    // ---- Wiring ----------------------------------------------------------------------------------------

    [Fact]
    public void Stylesheet_IsLinkedAfterDashboard_AndBeforeApp_InTheDocumentedOrder()
    {
        var app = DashboardStylesTests.AppRazor;
        var order = new[]
        {
            "lib/bootstrap/dist/css/bootstrap.min.css", "css/tokens.css", "css/bootstrap-bridge.css", "css/base.css", "css/components.css",
            "css/trip-surfaces.css", "css/dashboard.css", "css/list-pages.css", "css/app.css", "TripPlanner.Web.styles.css"
        };
        var positions = order.Select(o => app.IndexOf(o, StringComparison.Ordinal)).ToArray();

        Assert.DoesNotContain(-1, positions);
        Assert.Equal(positions.OrderBy(p => p), positions);
    }

    [Fact]
    public void EveryTopLevelRule_IsInsideAMediaScreenBlock()
    {
        var headers = TopLevelHeaders(ListPagesCss);

        Assert.NotEmpty(headers);
        Assert.All(headers, header => Assert.True(
            header.StartsWith("@media screen", StringComparison.Ordinal),
            $"Top-level block '{header}' is not inside @media screen (FR-044)."));
    }

    // ---- Tokens only -----------------------------------------------------------------------------------

    [Fact]
    public void Stylesheet_HasAtMostOneImportant_AndItCarriesASameLineReason()
    {
        var uses = Regex.Matches(ListPagesCss, @"!important[^\r\n]*").Select(m => m.Value).ToList();

        Assert.True(uses.Count <= 1, $"list-pages.css has {uses.Count} !important uses; only the Drafts frame body padding is allowed.");
        Assert.All(uses, use => Assert.Matches(@"/\*\s*\S.*\*/", use));
    }

    [Fact]
    public void Stylesheet_HasNoRawColorLiteral_AndSystemColorsOnlyInsideForcedColors()
    {
        var text = Strip(ListPagesCss);
        Assert.DoesNotMatch(@"(?<![&\w-])#[0-9a-fA-F]{3,8}\b|\b(?:rgb|rgba|hsl|hsla|hwb|lab|lch|oklab|oklch)\(", text);

        var outsideForcedColors = new System.Text.StringBuilder();
        foreach (var rule in DashboardStylesTests.Parse(ListPagesCss).Where(r => !r.Media.Contains("forced-colors", StringComparison.Ordinal)))
        {
            outsideForcedColors.Append(rule.Selector).Append('{').Append(rule.Body).Append('}');
        }

        Assert.DoesNotMatch(@"\b(?:CanvasText|Canvas|Highlight|HighlightText|ButtonText|ButtonFace|LinkText|GrayText|FieldText)\b", outsideForcedColors.ToString());
    }

    [Fact]
    public void EveryTokenNamed_IsDeclaredInTokensCss()
    {
        var used = Regex.Matches(Strip(ListPagesCss), @"var\(--(?<name>tp-[a-z0-9-]+)")
            .Select(m => m.Groups["name"].Value).Distinct().ToList();

        Assert.NotEmpty(used);
        foreach (var name in used)
        {
            Assert.Matches(@"--" + Regex.Escape(name) + @"\s*:", WebAssets.TokensCss);
        }
    }

    [Fact]
    public void Stylesheet_HasNoLiteralZIndex_NoTransition_AndNoAnimation()
    {
        var text = Strip(ListPagesCss);

        Assert.DoesNotMatch(@"z-index\s*:\s*-?\d", text);
        Assert.DoesNotMatch(@"(?<![-\w])(?:transition|animation)(?:-[a-z]+)?\s*:", text);
    }

    // ---- Shared state pattern --------------------------------------------------------------------------

    [Fact]
    public void ListState_IsARaisedSurface_FromTokens()
    {
        var state = Body(".tp-list-state", "@media screen");

        Assert.Contains("display: flex;", state);
        Assert.Contains("align-items: flex-start;", state);
        Assert.Contains("gap: var(--tp-space-3);", state);
        Assert.Contains("padding: var(--tp-space-4);", state);
        Assert.Contains("margin: 0 0 var(--tp-space-4);", state);
        Assert.Contains("background: var(--tp-surface-raised);", state);
        Assert.Contains("border: var(--tp-border-width) solid var(--tp-border);", state);
        Assert.Contains("border-radius: var(--tp-radius-lg);", state);
        Assert.Contains("box-shadow: var(--tp-shadow-1);", state);
        Assert.Contains("color: var(--tp-text);", state);
        Assert.Contains("min-inline-size: 0;", state);
        Assert.Contains("overflow-wrap: anywhere;", state);
    }

    [Fact]
    public void ListState_IconToneStackButtonHostFormAndLinkRules_Hold()
    {
        var icon = Body(".tp-list-state > svg:first-child", "@media screen");
        Assert.Contains("flex: 0 0 auto;", icon);
        Assert.Contains("font-size: var(--tp-text-lg);", icon);
        Assert.Contains("color: var(--tp-info);", icon);

        Assert.Contains("color: var(--tp-warning);", Body(".tp-list-state-warning > svg:first-child", "@media screen"));

        var stack = Body(".tp-list-state-stack", "@media screen");
        Assert.Contains("flex-direction: column;", stack);
        Assert.Contains("align-items: center;", stack);
        Assert.Contains("text-align: center;", stack);

        var button = Body(".tp-list-state .btn", "@media screen");
        Assert.Contains("display: inline-flex;", button);
        Assert.Contains("min-height: var(--tp-target-min);", button);

        var host = Body(".tp-list-state > .alert", "@media screen");
        Assert.Contains("margin: 0;", host);
        Assert.Contains("padding: 0;", host);
        Assert.Contains("border: 0;", host);
        Assert.Contains("background: transparent;", host);
        Assert.Contains("color: inherit;", host);

        var link = Body(".tp-list-state a:not(.btn)", "@media screen");
        Assert.Contains("color: var(--tp-link);", link);
        Assert.Contains("min-height: 1.5rem;", link);
    }

    [Fact]
    public void ListState_KeepsABoundaryUnderForcedColors()
        => Assert.Contains("border: 1px solid CanvasText;", Body(".tp-list-state", "forced-colors: active"));

    // ---- Trips -----------------------------------------------------------------------------------------

    private static string TripsScopedCss => File.ReadAllText(Path.Combine(WebAssets.WebRoot, "Components", "Pages", "Trips", "TripsIndex.razor.css"));

    [Fact]
    public void Trips_GridGap_IsTheDashboardGap_FromTokens()
    {
        var grid = Body(".trips-grid", "@media screen");

        Assert.Contains("--bs-gutter-x: var(--tp-space-3);", grid);
        Assert.Contains("--bs-gutter-y: var(--tp-space-3);", grid);
    }

    [Fact]
    public void Trips_NameClampsAtTwoLines_ScopedUnderTheGrid_AndDatesUseTabularNumerals()
    {
        var name = Body(".trips-grid .trip-card-name", "@media screen");

        Assert.Contains("-webkit-line-clamp: 2;", name);
        Assert.Contains("line-clamp: 2;", name);
        Assert.Contains("white-space: normal;", name);
        Assert.Contains("overflow-wrap: anywhere;", name);
        Assert.Contains("font-variant-numeric: tabular-nums;", Body(".trips-grid .trip-card-name + p", "@media screen"));
    }

    [Fact]
    public void Trips_PagerLinks_Are44px_AndADisabledLinkChangesShapeNotOnlyColor()
    {
        var pager = Body(".trips-pager .btn", "@media screen");
        Assert.Contains("min-height: var(--tp-target-min);", pager);
        Assert.Contains("display: inline-flex;", pager);

        var disabled = Body(".trips-pager .btn.disabled", "@media screen");
        Assert.Contains("opacity: 1;", disabled);
        Assert.Contains("background: var(--tp-surface);", disabled);
        Assert.Contains("color: var(--tp-disabled-text);", disabled);
        Assert.Contains("border-style: dashed;", disabled);
    }

    [Fact]
    public void Trips_NoTripCardRule_ExistsOutsideTheGrid()
    {
        var offenders = Rules
            .SelectMany(r => r.Selector.Split(',').Select(s => s.Trim()))
            .Where(s => s.Contains(".trip-card", StringComparison.Ordinal) && !s.StartsWith(".trips-grid", StringComparison.Ordinal))
            .ToList();

        Assert.True(offenders.Count == 0, $"list-pages.css styles the shared card outside .trips-grid: {string.Join(", ", offenders)}");
    }

    [Fact]
    public void Trips_FilterFields_Are44pxAtEveryWidth_AndTheDateColumnsHaveAMinimumFrom992px()
    {
        var rules = DashboardStylesTests.Parse(TripsScopedCss);

        var everyWidth = rules.Where(r => r.Media.Length == 0
            && r.Selector.Split(',').Select(s => s.Trim()).Contains(".trips-filter-card .form-control", StringComparer.Ordinal)).ToList();
        Assert.Single(everyWidth);
        Assert.Contains("min-height: var(--tp-target-min);", Squash(everyWidth[0].Body));

        var narrow = Squash(string.Join(' ', rules
            .Where(r => r.Media.Contains("max-width: 767.98px", StringComparison.Ordinal)
                && r.Selector.Contains(".trips-filter-card .form-control", StringComparison.Ordinal))
            .Select(r => r.Body)));
        Assert.DoesNotContain("2.75rem", narrow);
        Assert.Contains("font-size: 1rem;", narrow);

        var dates = rules.Single(r => r.Media.Contains("min-width: 992px", StringComparison.Ordinal)
            && r.Selector == ".trips-filter-card .col-lg-2");
        Assert.Contains("width: max(16.66666667%, 8.5rem);", Squash(dates.Body));
    }

    [Fact]
    public void Trips_SharedCardAndDashboardStylesheets_AreNotEdited()
    {
        // The card and the dashboard rail are shared with the dashboard; the Trips look is added around them.
        Assert.DoesNotContain("trips-grid", DashboardStylesTests.DashboardCss);
        Assert.DoesNotContain("trips-pager", DashboardStylesTests.DashboardCss);
        Assert.DoesNotContain("tp-list-state", DashboardStylesTests.DashboardCss);
    }

    // ---- Inbox drafts ----------------------------------------------------------------------------------

    private static string DraftCardScopedCss => File.ReadAllText(Path.Combine(WebAssets.WebRoot, "Components", "EmailIngestion", "DraftReviewCard.razor.css"));

    [Fact]
    public void Drafts_Frame_IsFlat_SoTheDraftCardsAreTheOnlyRaisedSurfaces()
    {
        var frame = Body(".inbox-drafts-page > .card.tp-table-card", "@media screen");
        Assert.Contains("background: transparent;", frame);
        Assert.Contains("border: 0;", frame);
        Assert.Contains("border-radius: 0;", frame);
        Assert.Contains("box-shadow: none;", frame);

        var header = Body(".inbox-drafts-page > .card.tp-table-card > .card-header", "@media screen");
        Assert.Contains("background: transparent;", header);
        Assert.Contains("border: 0;", header);
        Assert.Contains("padding-block: 0 var(--tp-space-3);", header);
        Assert.Contains("padding-inline: 0;", header);

        var body = Body(".inbox-drafts-page > .card.tp-table-card > .card-body", "@media screen");
        Assert.Contains("overflow: visible;", body);
        Assert.Contains("border-radius: 0;", body);
        Assert.Contains("padding: 0 !important;", body);
    }

    [Fact]
    public void Drafts_TheOneImportant_IsTheFrameBodyPadding_WithItsReasonOnTheSameLine()
    {
        var line = Regex.Matches(ListPagesCss, @"[^\r\n]*!important[^\r\n]*").Select(m => m.Value).Single();

        Assert.Contains("padding: 0 !important;", line);
        Assert.Matches(@"/\*\s*beats Bootstrap's .*\*/", line);
    }

    [Fact]
    public void Drafts_GroupHeadingPillCardTitleAndChooser_UseTokens()
    {
        var heading = Body(".draft-group h2", "@media screen");
        Assert.Contains("font-size: var(--tp-text-lg);", heading);
        Assert.Contains("font-weight: var(--tp-weight-semibold);", heading);
        Assert.Contains("border-radius: var(--tp-radius-pill);", Body(".draft-group h2 .badge", "@media screen"));

        Assert.Contains("border-radius: var(--tp-radius-lg);", Body(".draft-review-card", "@media screen"));
        var title = Body(".draft-review-card h3", "@media screen");
        Assert.Contains("font-size: var(--tp-text-lg);", title);
        Assert.Contains("font-weight: var(--tp-weight-semibold);", title);

        var chooser = Body(".draft-review-card .form-select", "@media screen");
        Assert.Contains("min-height: var(--tp-target-min);", chooser);
        Assert.Contains("max-width: 100%;", chooser);
    }

    [Theory]
    [InlineData("success")]
    [InlineData("info")]
    [InlineData("warning")]
    public void Drafts_StatusLine_UsesTheSoftFillOfItsOwnTone(string tone)
    {
        var line = Body(".draft-review-status", "@media screen");
        Assert.Contains("padding: var(--tp-space-2) var(--tp-space-3);", line);
        Assert.Contains("border-radius: var(--tp-radius-md);", line);
        Assert.Contains("font-size: var(--tp-text-sm);", line);

        var rule = Body($".draft-review-status[data-tone=\"{tone}\"]", "@media screen");
        Assert.Contains($"background: var(--tp-{tone}-soft);", rule);
        Assert.Contains($"color: var(--tp-{tone});", rule);
    }

    [Fact]
    public void Drafts_ADisabledAdd_KeepsAVisibleBorderAndMutedText()
    {
        var add = Body(".draft-review-actions .btn-primary", "@media screen");

        Assert.Contains("--bs-btn-disabled-bg: var(--tp-surface);", add);
        Assert.Contains("--bs-btn-disabled-color: var(--tp-muted);", add);
        Assert.Contains("--bs-btn-disabled-border-color: var(--tp-border-strong);", add);
        Assert.Contains("--bs-btn-disabled-opacity: 1;", add);
    }

    [Fact]
    public void Drafts_CardsAndStatusKeepABoundaryUnderForcedColors()
    {
        var boundary = Body(".draft-review-card", "forced-colors: active");

        Assert.Contains("border: 1px solid CanvasText;", boundary);
        Assert.Contains("border: 1px solid CanvasText;", Body(".draft-review-status", "forced-colors: active"));
    }

    [Fact]
    public void Drafts_ScopedLayout_WrapsTheBody_KeepsTheDetailsAt14rem_AndFillsTheCardBelow576px()
    {
        var rules = DashboardStylesTests.Parse(DraftCardScopedCss);
        string Scoped(string selector, string media = "")
            => Squash(string.Join(' ', rules.Where(r => r.Media.Contains(media, StringComparison.Ordinal) && r.Selector == selector).Select(r => r.Body)));

        Assert.Contains("flex-wrap: wrap;", Scoped(".draft-review-body"));
        var details = Scoped(".draft-review-details");
        Assert.Contains("flex: 1 1 14rem;", details);
        Assert.Contains("min-width: 0;", details);
        Assert.Contains("flex: 0 0 auto;", Scoped(".draft-review-actions"));
        Assert.Contains("min-height: var(--tp-target-min);", Scoped(".draft-review-actions .btn"));
        Assert.Contains("flex: 1 1 100%;", Scoped(".draft-review-actions", "max-width: 575.98px"));
    }

    [Fact]
    public void Drafts_ScopedCss_HoldsNoColor_AndTheStatusColorLivesInTheSharedSheet()
    {
        var scoped = Strip(DraftCardScopedCss);

        Assert.DoesNotMatch(@"(?<![-\w])color\s*:", scoped);
        Assert.DoesNotContain("data-tone", scoped);
        Assert.DoesNotMatch(@"(?<![&\w-])#[0-9a-fA-F]{3,8}\b|\b(?:rgb|rgba|hsl|hsla)\(", scoped);
    }

    [Fact]
    public void Drafts_NoRule_ReachesAnotherPage()
    {
        // The draft card and group exist only on the Inbox drafts page, and the frame rules start with its page hook.
        var draftSelectors = Rules.SelectMany(r => r.Selector.Split(',').Select(s => s.Trim()))
            .Where(s => s.Contains(".inbox-drafts-page", StringComparison.Ordinal))
            .ToList();

        Assert.NotEmpty(draftSelectors);
        Assert.All(draftSelectors, s => Assert.StartsWith(".inbox-drafts-page", s, StringComparison.Ordinal));
        Assert.DoesNotContain("draft-review", File.ReadAllText(Path.Combine(WebAssets.WebRoot, "Components", "Pages", "Trips", "TripsIndex.razor")));
        Assert.DoesNotContain("draft-group", File.ReadAllText(Path.Combine(WebAssets.WebRoot, "Components", "Pages", "Favorites.razor")));
    }

    // ---- Favorites -------------------------------------------------------------------------------------

    private const string FromTablet = "min-width: 768px";
    private const string Stacked = "max-width: 767.98px";

    private static string FavoritesScopedCss => File.ReadAllText(Path.Combine(WebAssets.WebRoot, "Components", "Pages", "Favorites.razor.css"));

    private static string FavoritesMarkup => File.ReadAllText(Path.Combine(WebAssets.WebRoot, "Components", "Pages", "Favorites.razor"));

    [Fact]
    public void Favorites_Frame_IsFlat_AndTheTableCardAppearsOnlyFrom768px()
    {
        var frame = Body(".favorites-card.tp-table-card", "@media screen");
        Assert.Contains("background: transparent;", frame);
        Assert.Contains("border: 0;", frame);
        Assert.Contains("border-radius: 0;", frame);
        Assert.Contains("box-shadow: none;", frame);
        var header = Body(".favorites-card.tp-table-card > .card-header", "@media screen");
        Assert.Contains("background: transparent;", header);
        Assert.Contains("border: 0;", header);
        Assert.Contains("padding-inline: 0;", header);
        var body = Body(".favorites-card.tp-table-card > .card-body", "@media screen");
        Assert.Contains("overflow: visible;", body);
        Assert.DoesNotContain("!important", body);

        var tableCard = Body(".favorites-card .table-responsive", FromTablet);
        Assert.Contains("background: var(--tp-surface-raised);", tableCard);
        Assert.Contains("border: 1px solid var(--tp-border);", tableCard);
        Assert.Contains("border-radius: var(--tp-radius-lg);", tableCard);
        Assert.Contains("box-shadow: var(--tp-shadow-1);", tableCard);
        var phone = Body(".favorites-card .table-responsive", Stacked);
        Assert.Contains("overflow: visible;", phone);
        Assert.Contains("border: 0;", phone);
        Assert.Contains("box-shadow: none;", phone);
    }

    [Fact]
    public void Favorites_TabsSearchAndNoticeDismiss_AreAtLeast44px_AndTheCurrentTabHasAnEdge()
    {
        var tab = Body(".favorites-tabs .nav-link", "@media screen");
        Assert.Contains("display: inline-flex;", tab);
        Assert.Contains("min-height: var(--tp-target-min);", tab);
        Assert.Contains("box-shadow: inset 0 -3px 0 var(--tp-primary);", Body(".favorites-tabs .nav-link[aria-current=\"page\"]", "@media screen"));
        Assert.Contains("border-bottom: 3px solid Highlight;", Body(".favorites-tabs .nav-link[aria-current=\"page\"]", "forced-colors: active"));
        Assert.Contains("min-height: var(--tp-target-min);", Body("#favorite-search", "@media screen"));
        var close = Body(".favorites-card .btn-close", "@media screen");
        Assert.Contains("min-width: var(--tp-target-min);", close);
        Assert.Contains("min-height: var(--tp-target-min);", close);
    }

    [Fact]
    public void Favorites_AiryTable_UsesTheVariableBlock_AndTokenPaddingFrom768px()
    {
        var table = Body(".favorites-table", FromTablet);
        Assert.Contains("--bs-table-striped-bg: transparent;", table);
        Assert.Contains("--bs-table-hover-bg: var(--tp-hover);", table);
        Assert.Contains("--bs-table-hover-color: var(--tp-text);", table);
        Assert.Contains("--bs-table-active-bg: var(--tp-primary-soft);", table);
        Assert.Contains("--bs-table-active-color: var(--tp-text);", table);
        Assert.Contains("width: 100%;", table);
        Assert.Contains("table-layout: auto;", table);
        Assert.DoesNotContain("min-width", table);

        var header = Body(".favorites-table > thead > tr > th", FromTablet);
        Assert.Contains("font-size: var(--tp-text-sm);", header);
        Assert.Contains("font-weight: var(--tp-weight-semibold);", header);
        Assert.Contains("text-transform: none;", header);
        Assert.Contains("letter-spacing: normal;", header);
        Assert.Contains("padding-block: var(--tp-space-3);", header);

        var cell = Body(".favorites-table > tbody > tr > *", FromTablet);
        Assert.Contains("padding-block: var(--tp-space-3);", cell);
        Assert.Contains("border-bottom: 1px solid var(--tp-border);", cell);
        Assert.Contains("vertical-align: middle;", cell);
        Assert.Contains("border-bottom-width: 0;", Body(".favorites-table > tbody > tr:last-child > *", FromTablet));
        Assert.Contains("height: 3rem;", Body(".favorites-table > tbody > tr", FromTablet));
        Assert.Contains("--bs-table-bg-state: var(--bs-table-hover-bg);", Body(".favorites-table > tbody > tr:focus-within > *", FromTablet));
        Assert.Contains("width: 3.75rem;", Body(".favorites-table .favorites-select-col", FromTablet));
    }

    [Fact]
    public void Favorites_NoAlternatingFill_TheStripedClassStaysInTheMarkup_AndItsFillIsTransparent()
    {
        Assert.DoesNotMatch(@"nth-(?:child|of-type)\(\s*(?:odd|even|2n)", Strip(ListPagesCss));
        Assert.Contains("table-striped", FavoritesMarkup);
        Assert.Contains("--bs-table-striped-bg: transparent;", Body(".favorites-table", FromTablet));
    }

    [Fact]
    public void Favorites_OptionB_SmallInlineLinksFrom768px_And44pxTargetsOnlyInTheStackedBlock()
    {
        // From 768px: 24px checkbox label, name link, and address button, so rows stay about 50px.
        Assert.Contains("min-width: 1.5rem;", Body(".favorites-check", FromTablet));
        Assert.Contains("min-height: 1.5rem;", Body(".favorites-check", FromTablet));
        var link = Body(".favorites-table .btn-link", FromTablet);
        Assert.Contains("min-height: 1.5rem;", link);
        Assert.Contains("display: inline-flex;", link);
        Assert.Contains("text-align: start;", link);

        // The checkbox keeps the 44px target token; the name and address links are 32px, and both exist only in the stacked block.
        Assert.Contains("min-height: 2rem;", Body(".favorites-table > tbody > tr > th .btn", Stacked));
        Assert.Contains("min-height: 2rem;", Body(".favorites-table > tbody > tr > td:nth-child(3) .btn", Stacked));
        Assert.Contains("min-width: var(--tp-target-min);", Body(".favorites-table > tbody .favorites-check", Stacked));
        Assert.Contains("min-height: var(--tp-target-min);", Body(".favorites-table > tbody .favorites-check", Stacked));
        Assert.Contains("min-height: var(--tp-target-min);", Body(".favorites-table > thead .favorites-check", Stacked));

        var outsideStacked = Rules
            .Where(r => !r.Media.Contains(Stacked, StringComparison.Ordinal)
                && (r.Selector.Contains(".btn-link", StringComparison.Ordinal) || r.Selector.Contains(".favorites-check", StringComparison.Ordinal)))
            .ToList();
        Assert.NotEmpty(outsideStacked);
        Assert.All(outsideStacked, r => Assert.DoesNotContain("--tp-target-min", r.Body));
    }

    [Fact]
    public void Favorites_Stacked_TurnsTheTableIntoBlocks_AndClipsTheHeadersWithoutHidingThem()
    {
        var blocks = Body(".favorites-table", Stacked);
        Assert.Contains("display: block;", blocks);
        Assert.Contains("min-width: 0;", blocks);
        Assert.Contains("display: none;", Body(".favorites-table > colgroup", Stacked));
        var list = Body(".favorites-table > tbody", Stacked);
        Assert.Contains("display: flex;", list);
        Assert.Contains("flex-direction: column;", list);
        Assert.Contains("gap: var(--tp-space-3);", list);

        var clip = Body(".favorites-table > thead > tr > th:not(:first-child)", Stacked);
        Assert.Contains("position: absolute;", clip);
        Assert.Contains("width: 1px;", clip);
        Assert.Contains("height: 1px;", clip);
        Assert.Contains("overflow: hidden;", clip);
        Assert.Contains("clip-path: inset(50%);", clip);
        Assert.DoesNotContain("display: none", clip);

        var card = Body(".favorites-table > tbody > tr", Stacked);
        Assert.Contains("display: grid;", card);
        Assert.Contains("grid-template-columns: var(--tp-target-min) minmax(0, 1fr) minmax(0, 1fr);", card);
        Assert.Contains("background: var(--tp-surface-raised);", card);
        Assert.Contains("border: 1px solid var(--tp-border);", card);
        Assert.Contains("border-radius: var(--tp-radius-lg);", card);
        Assert.Contains("box-shadow: var(--tp-shadow-1);", card);
        Assert.Contains("background: var(--tp-hover);", Body(".favorites-table > tbody > tr:not(.table-active):hover", Stacked));
        var selected = Body(".favorites-table > tbody > tr.table-active", Stacked);
        Assert.Contains("background: var(--tp-primary-soft);", selected);
        Assert.Contains("border-color: var(--tp-primary);", selected);
    }

    [Fact]
    public void Favorites_Stacked_CaptionsEmptyCellsAndTheSelectAllLabel_FollowTheContract()
    {
        // Owner decision (2026-12-22): no visible City and Country captions in the phone card; the values read as one muted line.
        var caption = Body(".favorites-table > tbody > tr > td[data-label]:nth-child(n+4)::before", Stacked);
        Assert.Contains("content: none;", caption);
        Assert.DoesNotContain("attr(data-label)", caption);
        Assert.Contains("color: var(--tp-muted);", Body(".favorites-table > tbody > tr > td[data-label]:nth-child(n+4)", Stacked));

        var ordered = Rules.Where(r => r.Media.Contains(Stacked, StringComparison.Ordinal)).Select(r => r.Selector).ToList();
        var grid = ordered.IndexOf(".favorites-table > tbody > tr > td[data-label]:nth-child(n+4)");
        var emptyCell = ordered.IndexOf(".favorites-table > tbody > tr > td[data-label]:empty");
        var emptyCaption = ordered.IndexOf(".favorites-table > tbody > tr > td[data-label]:empty::before");
        Assert.True(grid >= 0 && emptyCell > grid && emptyCaption > grid, "The empty-cell rules must come after the grid rule.");
        Assert.Contains("display: block;", Body(".favorites-table > tbody > tr > td[data-label]:empty", Stacked));
        Assert.Contains("content: none;", Body(".favorites-table > tbody > tr > td[data-label]:empty::before", Stacked));

        // The "Select all" text is a real element: shown in the stacked block, hidden from 768px, never generated.
        Assert.DoesNotMatch("content:\\s*\"Select all\"", ListPagesCss);
        Assert.Contains("display: none;", Body(".favorites-select-all-label", FromTablet));
        Assert.Contains("display: inline;", Body(".favorites-select-all-label", Stacked));
        Assert.Contains("min-height: var(--tp-target-min);", Body(".favorites-table > thead .favorites-check", Stacked));
    }

    [Fact]
    public void Favorites_ForcedColors_KeepTheTableCardRowCardAndSelectedRowBoundaries()
    {
        Assert.Contains("border: 1px solid CanvasText;", Body(".favorites-card .table-responsive", "forced-colors: active"));
        Assert.Contains("border: 1px solid CanvasText;", Body(".favorites-table > tbody > tr", "forced-colors: active"));
        Assert.Contains("border-color: Highlight;", Body(".favorites-table > tbody > tr.table-active", "forced-colors: active"));
    }

    [Fact]
    public void Favorites_ScopedCss_StickyToolbarSitsBelowTheChromeLayers_AndClearsTheHamburger()
    {
        var rules = DashboardStylesTests.Parse(FavoritesScopedCss);
        string Scoped(string selector, string media)
            => Squash(string.Join(' ', rules.Where(r => r.Media.Contains(media, StringComparison.Ordinal) && r.Selector == selector).Select(r => r.Body)));

        var sticky = Scoped(".favorites-card > .card-header", "@media screen and (min-width: 768px)");
        Assert.Contains("position: sticky;", sticky);
        Assert.Contains("top: var(--app-strip-height, 2.75rem);", sticky);
        Assert.Contains("z-index: var(--tp-z-sticky);", sticky);
        Assert.Contains("background: var(--tp-page);", sticky);
        Assert.Contains("padding-inline-start: 3.75rem;", Scoped(".favorites-card > .card-header", "max-width: 991.98px"));
        Assert.Contains("padding-block: var(--tp-space-2);", Scoped(".favorites-card > .card-header", "@media screen"));
        Assert.Contains("margin-block-end: var(--tp-space-4);", Scoped(".favorites-card-section", string.Empty));
        Assert.Contains("width: 3.75rem;", Scoped(".favorites-select-col", string.Empty));

        // No literal layer, no old offset, and nothing sticky below 768px (the sticky rule is the only one that sets a position).
        var css = Strip(FavoritesScopedCss);
        Assert.DoesNotMatch(@"z-index\s*:\s*\d", css);
        Assert.DoesNotContain("3.5rem", css);
        Assert.DoesNotMatch(@"(?<![-\w])top\s*:\s*3", css);
        Assert.All(rules.Where(r => r.Body.Contains("position: sticky", StringComparison.Ordinal)), r => Assert.Contains("min-width: 768px", r.Media));
    }

    // ---- Inbox history ---------------------------------------------------------------------------------

    [Fact]
    public void History_Frame_IsFlat_AndTheTableCardAppearsOnlyFrom768px()
    {
        var frame = Body(".inbox-history-page > .card.tp-table-card", "@media screen");
        Assert.Contains("background: transparent;", frame);
        Assert.Contains("border: 0;", frame);
        Assert.Contains("border-radius: 0;", frame);
        Assert.Contains("box-shadow: none;", frame);
        var header = Body(".inbox-history-page > .card.tp-table-card > .card-header", "@media screen");
        Assert.Contains("background: transparent;", header);
        Assert.Contains("border: 0;", header);
        Assert.Contains("padding-block: 0 var(--tp-space-3);", header);
        Assert.Contains("padding-inline: 0;", header);
        var body = Body(".inbox-history-page > .card.tp-table-card > .card-body", "@media screen");
        Assert.Contains("overflow: visible;", body);
        Assert.Contains("border-radius: 0;", body);

        var tableCard = Body(".inbox-history-page .table-responsive", FromTablet);
        Assert.Contains("background: var(--tp-surface-raised);", tableCard);
        Assert.Contains("border: 1px solid var(--tp-border);", tableCard);
        Assert.Contains("border-radius: var(--tp-radius-lg);", tableCard);
        Assert.Contains("box-shadow: var(--tp-shadow-1);", tableCard);
        var phone = Body(".inbox-history-page .table-responsive", Stacked);
        Assert.Contains("overflow: visible;", phone);
        Assert.Contains("border: 0;", phone);
        Assert.Contains("box-shadow: none;", phone);
    }

    [Fact]
    public void History_Table_JoinsTheAiryTableSelectorLists_WithTheSameVariableBlock()
    {
        var favorites = Body(".favorites-table", FromTablet);
        Assert.Equal(favorites, Body(".inbox-history-table", FromTablet));
        Assert.Contains("--bs-table-striped-bg: transparent;", favorites);
        Assert.DoesNotContain("min-width", Body(".inbox-history-table", FromTablet));

        foreach (var (favoritesSelector, historySelector) in new[]
        {
            (".favorites-table > thead > tr > th", ".inbox-history-table > thead > tr > th"),
            (".favorites-table > tbody > tr", ".inbox-history-table > tbody > tr"),
            (".favorites-table > tbody > tr > *", ".inbox-history-table > tbody > tr > *"),
            (".favorites-table > tbody > tr:last-child > *", ".inbox-history-table > tbody > tr:last-child > *"),
            (".favorites-table > tbody > tr:focus-within > *", ".inbox-history-table > tbody > tr:focus-within > *")
        })
        {
            Assert.Equal(Body(favoritesSelector, FromTablet), Body(historySelector, FromTablet));
        }

        var header = Body(".inbox-history-table > thead > tr > th", FromTablet);
        Assert.Contains("font-size: var(--tp-text-sm);", header);
        Assert.Contains("font-weight: var(--tp-weight-semibold);", header);
        Assert.Contains("padding-block: var(--tp-space-3);", header);
        var cell = Body(".inbox-history-table > tbody > tr > *", FromTablet);
        Assert.Contains("padding-block: var(--tp-space-3);", cell);
        Assert.Contains("border-bottom: 1px solid var(--tp-border);", cell);
        Assert.Contains("height: 3rem;", Body(".inbox-history-table > tbody > tr", FromTablet));
        Assert.Contains("--bs-table-hover-bg: var(--tp-hover);", favorites);
        Assert.DoesNotMatch(@"nth-(?:child|of-type)\(\s*(?:odd|even|2n)", Strip(ListPagesCss));
    }

    [Fact]
    public void History_Stacked_JoinsTheBlockClipAndListRules_AndTheCardIsABlockNotAGrid()
    {
        Assert.Equal(Body(".favorites-table", Stacked), Body(".inbox-history-table", Stacked));
        Assert.Contains("display: block;", Body(".inbox-history-table > tbody > tr", Stacked));
        Assert.DoesNotContain("display: grid;", Body(".inbox-history-table > tbody > tr", Stacked));
        var list = Body(".inbox-history-table > tbody", Stacked);
        Assert.Contains("display: flex;", list);
        Assert.Contains("flex-direction: column;", list);
        Assert.Contains("gap: var(--tp-space-3);", list);

        // No select column: every header cell is clipped and stays in the tree.
        var clip = Body(".inbox-history-table.tp-card-table > thead > tr > th", Stacked);
        Assert.Contains("position: absolute;", clip);
        Assert.Contains("clip-path: inset(50%);", clip);
        Assert.DoesNotContain("display: none", clip);

        var card = Body(".inbox-history-table > tbody > tr", Stacked);
        Assert.Contains("background: var(--tp-surface-raised);", card);
        Assert.Contains("border: 1px solid var(--tp-border);", card);
        Assert.Contains("border-radius: var(--tp-radius-lg);", card);
        Assert.Contains("box-shadow: var(--tp-shadow-1);", card);
        Assert.Contains("padding: var(--tp-space-3) var(--tp-space-4);", card);
        Assert.Contains("background: var(--tp-hover);", Body(".inbox-history-table > tbody > tr:hover", Stacked));
        var reset = Body(".inbox-history-table.tp-card-table > tbody > tr > *", Stacked);
        Assert.Contains("background: none;", reset);
        Assert.Contains("box-shadow: none;", reset);
        Assert.Contains("border: 0;", reset);
    }

    [Fact]
    public void History_Stacked_TheSubjectLeadsInTheDisplayFace_AndTheOtherFieldsAreCaptionAndValuePairs()
    {
        var subject = Body(".inbox-history-table > tbody > tr > td:first-child", Stacked);
        Assert.Contains("font-family: var(--tp-font-display);", subject);
        Assert.Contains("font-size: var(--tp-text-lg);", subject);
        Assert.Contains("font-weight: var(--tp-weight-semibold);", subject);

        var pair = Body(".inbox-history-table > tbody > tr > td[data-label]", Stacked);
        Assert.Contains("display: flex;", pair);
        Assert.Contains("flex-wrap: wrap;", pair);
        var caption = Body(".inbox-history-table > tbody > tr > td[data-label]::before", Stacked);
        Assert.Contains("flex: 0 0 max(5.5rem, 34%);", caption);
        var generic = caption.IndexOf("content: attr(data-label);", StringComparison.Ordinal);
        var empty = caption.IndexOf("content: attr(data-label) / \"\";", StringComparison.Ordinal);
        Assert.True(generic >= 0 && empty > generic, "Both caption declarations must exist, the alt-text form second.");
        var ordered = Rules.Where(r => r.Media.Contains(Stacked, StringComparison.Ordinal)).Select(r => r.Selector).ToList();
        var grid = ordered.IndexOf(".inbox-history-table > tbody > tr > td[data-label]");
        var emptyCell = ordered.IndexOf(".inbox-history-table > tbody > tr > td[data-label]:empty");
        Assert.True(grid >= 0 && emptyCell > grid, "The empty-cell rule must come after the grid rule.");
        Assert.Contains("content: none;", Body(".inbox-history-table > tbody > tr > td[data-label]:empty::before", Stacked));
    }

    [Fact]
    public void History_ActionCell_WithoutAButtonTakesNoSpace_AndOutranksTheCellReset()
    {
        const string selector = ".inbox-history-table > tbody > tr > .inbox-history-action:not(:has(.btn))";
        var rule = Body(selector, Stacked);
        Assert.Contains("display: block;", rule);
        Assert.Contains("padding: 0;", rule);

        // The reset is (0,2,2); the action rule must be more specific or the empty cell keeps its padding.
        Assert.Equal(3, Regex.Count(selector, @"\.[a-z-]+"));
        Assert.Equal(2, Regex.Count(".inbox-history-table.tp-card-table > tbody > tr > *", @"\.[a-z-]+"));

        // The 44 by 44 re-process control comes from the shared icon-button rule in components.css, not from here.
        Assert.Contains("min-width: var(--tp-target-min);", Squash(WebAssets.Css("components.css")));
        Assert.DoesNotContain("inbox-history-action .btn", Strip(ListPagesCss));
    }

    [Fact]
    public void History_StatusBadge_WrapsAtEveryWidth()
    {
        var badge = Body(".inbox-history-table .badge", "@media screen");
        Assert.Contains("display: inline-flex;", badge);
        Assert.Contains("white-space: normal;", badge);
        Assert.Contains("text-align: start;", badge);
    }

    [Fact]
    public void History_ForcedColors_KeepTheTableCardAndRowCardBoundaries()
    {
        Assert.Contains("border: 1px solid CanvasText;", Body(".inbox-history-page .table-responsive", "forced-colors: active"));
        Assert.Contains("border: 1px solid CanvasText;", Body(".inbox-history-table > tbody > tr", "forced-colors: active"));
        Assert.Contains("border: 1px solid CanvasText;", Body(".inbox-history-table .badge", "forced-colors: active"));
    }

    [Fact]
    public void History_StackedRules_StayInsideTheNarrowBlock_AndNoRuleReachesAnotherPage()
    {
        var stackedOnly = Rules.Where(r => r.Selector.Contains("inbox-history-table", StringComparison.Ordinal)
            && (r.Body.Contains("flex-wrap", StringComparison.Ordinal) || r.Body.Contains("clip-path", StringComparison.Ordinal) || r.Body.Contains("flex: 0 0", StringComparison.Ordinal))).ToList();
        Assert.NotEmpty(stackedOnly);
        Assert.All(stackedOnly, r => Assert.Contains(Stacked, r.Media));

        var selectors = Rules.SelectMany(r => r.Selector.Split(',').Select(s => s.Trim()))
            .Where(s => s.Contains("inbox-history", StringComparison.Ordinal))
            .ToList();
        Assert.NotEmpty(selectors);
        Assert.All(selectors, s => Assert.StartsWith(".inbox-history-", s, StringComparison.Ordinal));
    }

    // ---- Cross-cutting ---------------------------------------------------------------------------------

    private static string PageFile(params string[] parts) => File.ReadAllText(Path.Combine([WebAssets.WebRoot, "Components", .. parts]));

    private static readonly string[] PageHooks =
    [
        ".trips-grid", ".trips-pager", ".trips-filter-card", ".favorites-", "#favorite-", ".inbox-drafts-page", ".inbox-history-",
        ".draft-group", ".draft-review-", ".tp-list-state"
    ];

    [Fact]
    public void EverySelector_StartsWithAPageHook_OrIsAListStateForm_SoNothingReachesAnotherPage()
    {
        var selectors = Rules.SelectMany(r => r.Selector.Split(',').Select(s => s.Trim())).Where(s => s.Length > 0).ToList();

        Assert.NotEmpty(selectors);
        Assert.All(selectors, s => Assert.True(
            PageHooks.Any(hook => s.StartsWith(hook, StringComparison.Ordinal)),
            $"Selector '{s}' does not start with a page hook or a .tp-list-state form."));
    }

    [Fact]
    public void FourPages_UseTheStandardHeader_AndNoStylesheetRestylesIt()
    {
        foreach (var page in new[]
        {
            PageFile("Pages", "Trips", "TripsIndex.razor"), PageFile("Pages", "Favorites.razor"),
            PageFile("Pages", "EmailIngestion", "InboxDrafts.razor"), PageFile("Pages", "EmailIngestion", "InboxHistory.razor")
        })
        {
            Assert.Contains("<EntryPageHeading", page);
            Assert.DoesNotContain("WrapTitle", page);
        }

        var sheets = new[]
        {
            Strip(ListPagesCss), Strip(PageFile("Pages", "Trips", "TripsIndex.razor.css")), Strip(PageFile("Pages", "Favorites.razor.css")),
            Strip(PageFile("EmailIngestion", "DraftReviewCard.razor.css"))
        };
        Assert.All(sheets, css => Assert.DoesNotMatch(@"EntryPageHeading|entry-page-heading|(?<![\w-])h1\b", css));
    }

    [Fact]
    public void ThePagesAndTheirScopedSheets_UseNoImportantBeyondTheDraftsFrame_NoRawColor_NoLiteralLayer_AndNoMotion()
    {
        var scoped = new[]
        {
            Strip(PageFile("Pages", "Trips", "TripsIndex.razor.css")), Strip(PageFile("Pages", "Favorites.razor.css")),
            Strip(PageFile("EmailIngestion", "DraftReviewCard.razor.css"))
        };

        Assert.Single(Regex.Matches(Strip(ListPagesCss), "!important"));
        Assert.All(scoped, css =>
        {
            Assert.DoesNotContain("!important", css);
            Assert.DoesNotMatch(@"(?<![&\w-])#[0-9a-fA-F]{3,8}\b|\b(?:rgb|rgba|hsl|hsla)\(", css);
            Assert.DoesNotMatch(@"z-index\s*:\s*-?\d", css);
            Assert.DoesNotMatch(@"(?<![-\w])(?:transition|animation)(?:-[a-z]+)?\s*:", css);
        });
    }

    [Fact]
    public void EveryNewSurface_HasAForcedColorsRule_WithSystemColorsOnly()
    {
        var forced = Rules.Where(r => r.Media.Contains("forced-colors: active", StringComparison.Ordinal)).ToList();
        string Selectors() => string.Join(' ', forced.Select(r => r.Selector));

        foreach (var surface in new[]
        {
            ".tp-list-state", ".draft-review-card", ".draft-review-status", ".draft-group h2 .badge",
            ".favorites-card .table-responsive", ".favorites-table > tbody > tr", ".favorites-table > tbody > tr.table-active",
            ".favorites-tabs .nav-link[aria-current=\"page\"]", ".inbox-history-page .table-responsive", ".inbox-history-table > tbody > tr", ".inbox-history-table .badge"
        })
        {
            Assert.Contains(surface, Selectors());
        }

        Assert.All(forced, r => Assert.Matches(@"\b(?:CanvasText|Highlight)\b", r.Body));
        Assert.All(forced, r => Assert.DoesNotMatch(@"var\(--tp-(?:primary|success|warning|danger|info)", r.Body));
    }

    [Fact]
    public void SpacingDeclarations_UseSpacingTokens()
    {
        var spacing = Regex.Matches(Strip(ListPagesCss), @"(?<![-\w])(?:gap|row-gap|column-gap|margin(?:-[a-z]+)*|padding(?:-[a-z]+)*)\s*:\s*(?<value>[^;]+);");

        Assert.NotEmpty(spacing);
        foreach (Match match in spacing)
        {
            var value = match.Groups["value"].Value.Replace("!important", string.Empty, StringComparison.Ordinal).Trim();
            Assert.Matches(@"^(?:(?:0|auto|\.125rem|var\(--tp-space-[1-9]\)|calc\(var\(--tp-space-[1-9]\) \* -1\))(?:\s+|$))+$", value);
        }

        // Stacked blocks sit at least --tp-space-4 apart; the card grid gap is --tp-space-3.
        Assert.Contains("margin: 0 0 var(--tp-space-4);", Body(".tp-list-state", "@media screen"));
        Assert.Contains("--bs-gutter-x: var(--tp-space-3);", Body(".trips-grid", "@media screen"));
        Assert.Matches(@"--tp-space-4\s*:\s*1rem", WebAssets.TokensCss);
        Assert.Matches(@"--tp-space-5\s*:\s*1\.5rem", WebAssets.TokensCss);
    }

    [Fact]
    public void SharedStylesheets_AreByteIdenticalToTheirPreFeatureContent()
    {
        // SHA-256 of each file with LF line endings; components, dashboard and tokens re-recorded for the Deep Pacific look.
        var recorded = new Dictionary<string, string>
        {
            ["app.css"] = "551AC7D8C6BFE2E2A8A77628B212A2B9EBB80510ADC61F0E55250C3D936A37F7",
            ["components.css"] = "F159D2856391BDA8EB0FFCF8A2FB2CF64D65EFBC84499EB0D25F4A239679CFA1",
            ["trip-surfaces.css"] = "19FCFE9CAD742DE5A5F8120855591281176C38307175A9D1B58A6B3E2B15DEEA",
            ["dashboard.css"] = "D236FEB976A7A8C4BBA1C9494C7765A4FF19F720639DFB5F76038529A9EB9D3B",
            ["tokens.css"] = "4E08757FC3744BD0F3C1A97589BF488512736961189961D0A3856303EDBA3ECC"
        };

        foreach (var (file, hash) in recorded)
        {
            var text = WebAssets.Css(file).Replace("\r\n", "\n", StringComparison.Ordinal);
            var actual = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text)));
            Assert.True(hash == actual, $"{file} changed (feature 050 adds list-pages.css and edits no shared stylesheet).");
        }
    }
}
