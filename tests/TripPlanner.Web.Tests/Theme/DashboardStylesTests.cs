using System.Text.RegularExpressions;

namespace TripPlanner.Web.Tests.Theme;

/// <summary>
/// The dashboard stylesheet and script contracts (048): wiring, tokens only, bottom-bar coexistence, the contour and
/// accent rules with recomputed contrast, targets and focus, the rail and grid, and the forced-colors and
/// reduced-motion conditions. Like the other style tests they read the files and assert structure.
/// </summary>
public sealed class DashboardStylesTests
{
    internal sealed record Rule(string Media, string Selector, string Body);

    private static string Read(params string[] relative) => File.ReadAllText(Path.Combine([WebAssets.WebRoot, .. relative]));

    internal static string DashboardCss => WebAssets.Css("dashboard.css");
    internal static string DashboardJs => Read("wwwroot", "js", "dashboard.js");
    internal static string AppRazor => Read("Components", "App.razor");
    internal static string MainLayoutCss => Read("Components", "Layout", "MainLayout.razor.css");

    internal static string StripComments(string css) => Regex.Replace(css, @"/\*.*?\*/", string.Empty, RegexOptions.Singleline);

    /// <summary>Flattens a stylesheet into rules, remembering the at-rule (media query) each one sits in.</summary>
    internal static List<Rule> Parse(string css, string media = "")
    {
        var rules = new List<Rule>();
        var text = StripComments(css);
        var position = 0;
        while (position < text.Length)
        {
            var open = text.IndexOf('{', position);
            if (open < 0) break;

            var header = text[position..open].Trim();
            var depth = 1;
            var index = open + 1;
            while (index < text.Length && depth > 0)
            {
                if (text[index] == '{') depth++;
                else if (text[index] == '}') depth--;
                index++;
            }

            var inner = text[(open + 1)..(index - 1)];
            if (header.StartsWith('@'))
            {
                rules.AddRange(Parse(inner, string.IsNullOrEmpty(media) ? header : $"{media} {header}"));
            }
            else
            {
                rules.Add(new Rule(media, Regex.Replace(header, @"\s+", " "), inner));
            }

            position = index;
        }

        return rules;
    }

    private static IEnumerable<Rule> RulesFor(string selector, string? media = null)
        => Parse(DashboardCss).Where(r => (media is null || r.Media.Contains(media, StringComparison.Ordinal))
            && r.Selector.Split(',').Select(s => s.Trim()).Contains(selector, StringComparer.Ordinal));

    // ---- Wiring ----------------------------------------------------------------------------------------

    [Fact]
    public void Stylesheet_IsLinkedAfterTripSurfaces_AndBeforeApp()
    {
        var surfaces = AppRazor.IndexOf("css/trip-surfaces.css", StringComparison.Ordinal);
        var dashboard = AppRazor.IndexOf("css/dashboard.css", StringComparison.Ordinal);
        var app = AppRazor.IndexOf("css/app.css", StringComparison.Ordinal);

        Assert.True(surfaces >= 0 && dashboard > surfaces && app > dashboard, "dashboard.css must sit between trip-surfaces.css and app.css.");
    }

    [Fact]
    public void Script_ExportsOnlyIsWideViewport_AndItsBreakpointEqualsTheStylesheets()
    {
        var exports = Regex.Matches(DashboardJs, @"\bexport\b");
        Assert.Single(exports);
        Assert.Matches(@"export\s+function\s+isWideViewport\s*\(\s*\)", DashboardJs);
        Assert.DoesNotContain("addEventListener", DashboardJs);
        Assert.DoesNotContain("document.", DashboardJs);

        var literal = Regex.Match(DashboardJs, @"matchMedia\(""(?<query>[^""]+)""\)");
        Assert.True(literal.Success);
        Assert.Equal("(min-width: 768px)", literal.Groups["query"].Value);
        Assert.Contains("@media " + literal.Groups["query"].Value, StripComments(DashboardCss));
        Assert.Contains("@media (min-width: 992px)", StripComments(DashboardCss));
    }

    // ---- Tokens only -----------------------------------------------------------------------------------

    [Fact]
    public void Stylesheet_HasNoImportant()
        => Assert.DoesNotContain("!important", StripComments(DashboardCss));

    [Fact]
    public void EveryTokenNamed_IsDeclaredInTokensCss()
    {
        var used = Regex.Matches(StripComments(DashboardCss), @"var\(--(?<name>tp-[a-z0-9-]+)")
            .Select(m => m.Groups["name"].Value).Distinct().ToList();

        Assert.NotEmpty(used);
        foreach (var name in used)
        {
            Assert.Matches(@"--" + Regex.Escape(name) + @"\s*:", WebAssets.TokensCss);
        }
    }

    private static readonly Regex TokenisedProperty = new(
        @"(?<![-\w])(?<prop>(?:padding|margin)(?:-(?:inline|block)(?:-(?:start|end))?)?|gap|row-gap|column-gap|border-radius|box-shadow|transition|animation)\s*:\s*(?<value>[^;}]+)",
        RegexOptions.Compiled);

    internal static IEnumerable<string> RawScaleViolations(string css)
    {
        foreach (Match m in TokenisedProperty.Matches(StripComments(css)))
        {
            var value = m.Groups["value"].Value.Trim();
            var prop = m.Groups["prop"].Value;
            var allowedKeyword = value is "inherit" or "initial" or "unset"
                || Regex.IsMatch(value, @"^(0|auto)(\s+(0|auto))*$")
                || (prop is "transition" or "animation" && value == "none");
            var percentage = Regex.IsMatch(value, @"^-?\d+(\.\d+)?%(\s+-?\d+(\.\d+)?%)*$");
            if (!value.Contains("var(", StringComparison.Ordinal) && !allowedKeyword && !percentage)
            {
                yield return $"{prop}: {value}";
            }
        }
    }

    [Fact]
    public void ScaleProperties_UseTokensZeroAutoInheritOrPercentages()
        => Assert.Empty(RawScaleViolations(DashboardCss));

    [Fact]
    public void TheScaleScanner_FlagsKnownBadSamples()
    {
        Assert.NotEmpty(RawScaleViolations(".x { padding: 12px; }"));
        Assert.NotEmpty(RawScaleViolations(".x { margin-inline: .5rem 1rem; }"));
        Assert.NotEmpty(RawScaleViolations(".x { gap: 8px; }"));
        Assert.NotEmpty(RawScaleViolations(".x { border-radius: 6px; }"));
        Assert.NotEmpty(RawScaleViolations(".x { box-shadow: 0 1px 2px black; }"));
        Assert.NotEmpty(RawScaleViolations(".x { transition: all 120ms; }"));
        Assert.Empty(RawScaleViolations(".x { padding: var(--tp-space-2) 0; margin: 0 auto; transition: none; }"));
    }

    // ---- Offset and layers -----------------------------------------------------------------------------

    [Fact]
    public void TheStylesheet_AddsNoFixedStickyBottomOrLayer_AndTheShellKeepsTheBarOffset()
    {
        var css = StripComments(DashboardCss);
        Assert.DoesNotMatch(@"position\s*:\s*(fixed|sticky)", css);
        Assert.DoesNotMatch(@"(?<![-\w])bottom\s*:", css);
        Assert.DoesNotMatch(@"z-index", css);
        Assert.Matches(@"\.app-content\s*\{[^}]*calc\(1\.25rem \+ var\(--tp-bottom-nav-offset\)\)", MainLayoutCss);
    }

    // ---- Ridge line ------------------------------------------------------------------------------------

    [Fact]
    public void TheRidgeLine_IsOnTheHeroCardsOnly_BuiltFromTokens()
    {
        Assert.DoesNotContain("ridge-line.svg", DashboardCss, StringComparison.Ordinal);
        var withRidge = Parse(WebAssets.Css("components.css"))
            .Where(r => r.Body.Contains("ridge-line.svg", StringComparison.Ordinal))
            .ToList();

        var rule = Assert.Single(withRidge);
        Assert.Equal(".dash-now::before, .dash-hero::before, .brand-surface::before", rule.Selector);
        Assert.Contains("color-mix(in srgb, var(--tp-primary) 12%, var(--tp-surface-raised))", rule.Body);
        Assert.Contains("pointer-events: none", rule.Body);
        Assert.Contains("background-color: var(--tp-surface-raised)",
            string.Join(' ', Parse(DashboardCss).Where(r => r.Selector.Contains(".dash-now", StringComparison.Ordinal) && r.Media == string.Empty).Select(r => r.Body)));
    }

    [Theory]
    [InlineData("text")]
    [InlineData("muted")]
    [InlineData("link")]
    [InlineData("secondary")]
    public void TextOnTheRidgeLine_MeetsContrast_InBothThemes(string role)
    {
        var tokens = WebAssets.LightDarkHexTokens();
        foreach (var night in new[] { false, true })
        {
            var primary = night ? tokens["tp-primary"].Night : tokens["tp-primary"].Day;
            var raised = night ? tokens["tp-surface-raised"].Night : tokens["tp-surface-raised"].Day;
            var foreground = night ? tokens["tp-" + role].Night : tokens["tp-" + role].Day;
            var line = Wcag.Mix(primary, raised, 0.12);

            var ratio = Wcag.Ratio(foreground, line);

            Assert.True(ratio >= 4.5, $"{(night ? "Night" : "Day")}: --tp-{role} {foreground} on the ridge line {line} is {ratio:0.00}:1.");
        }
    }

    [Fact]
    public void ErrorText_AndTheProgressTrack_MeetTheirContrast_InBothThemes()
    {
        var tokens = WebAssets.LightDarkHexTokens();
        foreach (var night in new[] { false, true })
        {
            string P(string name) => night ? tokens[name].Night : tokens[name].Day;
            Assert.True(Wcag.Ratio(P("tp-text"), P("tp-danger-soft")) >= 4.5, $"{(night ? "Night" : "Day")} text on danger-soft");
            Assert.True(Wcag.Ratio(P("tp-border-strong"), P("tp-surface-raised")) >= 3.0, $"{(night ? "Night" : "Day")} track outline on the card");
            Assert.True(Wcag.Ratio(P("tp-border-strong"), P("tp-surface")) >= 3.0, $"{(night ? "Night" : "Day")} track outline on its own fill");
        }
    }

    // ---- Accent ----------------------------------------------------------------------------------------

    [Fact]
    public void TheAccent_IsOnlyTheProgressFill()
    {
        var css = StripComments(DashboardCss);
        var offenders = Parse(DashboardCss)
            .Where(r => r.Body.Contains("--tp-accent", StringComparison.Ordinal))
            .ToList();

        var rule = Assert.Single(offenders);
        Assert.Equal(".dash-progress-fill", rule.Selector);
        Assert.DoesNotContain("--tp-accent-text", css);
        Assert.DoesNotContain("--tp-warning", css);

        var track = Assert.Single(Parse(DashboardCss), r => r.Selector == ".dash-progress" && r.Media == string.Empty);
        Assert.Contains("var(--tp-border-strong)", track.Body);
        Assert.Contains("var(--tp-surface)", track.Body);
        Assert.Contains("var(--tp-radius-pill)", track.Body);
    }

    // ---- Targets and focus -----------------------------------------------------------------------------

    [Theory]
    [InlineData(".dash-attention-row")]
    [InlineData(".dash-attention-toggle")]
    [InlineData(".dash-now-actions .btn")]
    [InlineData(".dash-retry")]
    [InlineData(".dash-hero .btn")]
    [InlineData(".dash-all-trips")]
    [InlineData(".dash-plan")]
    public void EveryAction_DeclaresTheMinimumTarget(string selector)
    {
        var rule = Assert.Single(RulesFor(selector), r => r.Body.Contains("min-block-size", StringComparison.Ordinal));

        Assert.Contains("min-block-size: var(--tp-target-min)", rule.Body);
        Assert.Contains("min-inline-size: var(--tp-target-min)", rule.Body);
    }

    [Theory]
    [InlineData(".dash-rail:focus-visible")]
    [InlineData(".dash-attention-row:focus-visible")]
    [InlineData(".dash-attention-toggle:focus-visible")]
    [InlineData(".dash-all-trips:focus-visible")]
    [InlineData(".dash-retry:focus-visible")]
    [InlineData(".dash-rail-item a:focus-visible")]
    [InlineData(".dash-now-name a:focus-visible")]
    public void EveryStop_DefinesAFocusRingFromTheFocusTokens(string selector)
    {
        var rule = RulesFor(selector).First(r => r.Media == string.Empty);

        Assert.Contains("outline: var(--tp-focus-width) solid var(--tp-focus)", rule.Body);
        Assert.Contains("outline-offset:", rule.Body);
    }

    [Fact]
    public void TheRailRing_SitsInsideTheBox_SoOverflowCannotClipIt()
    {
        var rule = RulesFor(".dash-rail:focus-visible").First(r => r.Media == string.Empty);

        Assert.Contains("outline-offset: calc(-1 * var(--tp-focus-width))", rule.Body);
    }

    // ---- Rail and grid ---------------------------------------------------------------------------------

    [Fact]
    public void TheRail_ScrollsSidewaysWithSnapContainmentAndAThinScrollbar()
    {
        var rail = RulesFor(".dash-rail").First(r => r.Media == string.Empty).Body;

        Assert.Contains("overflow-x: auto", rail);
        Assert.Contains("scroll-snap-type: x mandatory", rail);
        Assert.Contains("scroll-padding-inline: var(--tp-space-2)", rail);
        Assert.Contains("overscroll-behavior-x: contain", rail);
        Assert.Contains("scrollbar-width: thin", rail);
        Assert.Contains("scrollbar-color: var(--tp-border-strong) transparent", rail);

        var item = RulesFor(".dash-rail-item").First(r => r.Media == string.Empty).Body;
        Assert.Contains("flex: 0 0 80%", item);
        Assert.Contains("scroll-snap-align: start", item);
    }

    [Fact]
    public void FromTheTabletBreakpoint_TheRailBecomesATwoThenThreeColumnGrid()
    {
        var wide = Parse(DashboardCss).Where(r => r.Media == "@media (min-width: 768px)").ToList();
        var wider = Parse(DashboardCss).Where(r => r.Media == "@media (min-width: 992px)").ToList();

        Assert.Contains("overflow: visible", wide.Single(r => r.Selector == ".dash-rail").Body);
        var list = wide.Single(r => r.Selector == ".dash-rail-list").Body;
        Assert.Contains("display: grid", list);
        Assert.Contains("grid-template-columns: repeat(2, minmax(0, 1fr))", list);
        Assert.Contains("flex: none", wide.Single(r => r.Selector == ".dash-rail-item").Body);
        Assert.Contains("grid-template-columns: repeat(3, minmax(0, 1fr))", wider.Single(r => r.Selector == ".dash-rail-list").Body);
    }

    // ---- Conditions ------------------------------------------------------------------------------------

    [Fact]
    public void ForcedColors_KeepBordersDropTheRidgeLineAndUseSystemColors()
    {
        var forced = Parse(DashboardCss).Where(r => r.Media == "@media (forced-colors: active)").ToList();

        var cards = forced.First(r => r.Selector.Contains(".dash-now", StringComparison.Ordinal) && r.Body.Contains("border", StringComparison.Ordinal));
        Assert.Contains("border: 1px solid CanvasText", cards.Body);
        Assert.Contains(".dash-attention", cards.Selector);
        Assert.Contains(".dash-hero", cards.Selector);
        Assert.Contains("display: none", Parse(WebAssets.Css("components.css"))
            .Single(r => r.Media == "@media (forced-colors: active)" && r.Selector == ".dash-now::before, .dash-hero::before, .brand-surface::before").Body);
        Assert.Contains("border-color: CanvasText", forced.Single(r => r.Selector == ".dash-progress").Body);
        Assert.Contains("background: Highlight", forced.Single(r => r.Selector == ".dash-progress-fill").Body);
        Assert.Contains("color: LinkText", forced.First(r => r.Selector.Contains(".dash-now-name a", StringComparison.Ordinal) && r.Body.Contains("LinkText", StringComparison.Ordinal)).Body);
        Assert.Contains("outline-color: Highlight", string.Join(' ', forced.Select(r => r.Body)));
    }

    [Fact]
    public void ReducedMotion_StopsScrollSmoothing_AndEveryTransitionIsOptedInToNoPreference()
    {
        var reduce = Parse(DashboardCss).Where(r => r.Media == "@media (prefers-reduced-motion: reduce)").ToList();
        Assert.Contains("scroll-behavior: auto", reduce.Single(r => r.Selector == ".dash-rail").Body);
        Assert.Contains("transition: none", string.Join(' ', reduce.Select(r => r.Body)));

        var withTransition = Parse(DashboardCss)
            .Where(r => Regex.IsMatch(r.Body, @"(?<![-\w])transition\s*:") && !r.Body.Contains("transition: none", StringComparison.Ordinal))
            .ToList();
        Assert.NotEmpty(withTransition);
        Assert.All(withTransition, r => Assert.Equal("@media (prefers-reduced-motion: no-preference)", r.Media));
        Assert.Contains("var(--tp-duration-fast)", string.Join(' ', withTransition.Select(r => r.Body)));
        Assert.DoesNotMatch(@"animation\s*:", StripComments(DashboardCss));
    }

    // Retirements (T081): what the photo hero and the old Home composition left behind is gone.

    private static readonly string[] RetiredSelectors = [".hero-welcome", ".hero-media", ".transport-cue", ".planning-tip"];

    [Fact]
    public void Retirements_NoStylesheetStylesTheRetiredHomeClasses()
    {
        var cssDirectory = Path.Combine(WebAssets.WebRoot, "wwwroot", "css");
        foreach (var file in Directory.EnumerateFiles(cssDirectory, "*.css", SearchOption.AllDirectories))
        {
            var css = StripComments(File.ReadAllText(file));
            foreach (var retired in RetiredSelectors)
            {
                Assert.False(css.Contains(retired, StringComparison.Ordinal), $"{Path.GetFileName(file)} still styles {retired}");
            }
        }
    }

    [Fact]
    public void Retirements_ThePhotoAndItsAttributionAreGone()
    {
        var brand = Path.Combine(WebAssets.WebRoot, "wwwroot", "img", "brand");
        Assert.False(File.Exists(Path.Combine(brand, "home-hero.jpg")));
        Assert.False(File.Exists(Path.Combine(brand, "ATTRIBUTION.md")));
        Assert.DoesNotContain("home-hero", WebAssets.Css("app.css"), StringComparison.Ordinal);
    }

    [Fact]
    public void Retirements_TokensDeclareNoHeroOrOnImageRoles()
    {
        var tokens = StripComments(WebAssets.TokensCss);
        Assert.DoesNotMatch(@"--tp-hero-", tokens);
        Assert.DoesNotMatch(@"--tp-on-image", tokens);
        Assert.DoesNotMatch(@"--tp-shadow-hero", tokens);
    }

    [Fact]
    public void Retirements_NoSourceFileReferencesRecentTripsList()
    {
        var src = Path.Combine(WebAssets.RepoRoot, "src");
        var offenders = Directory.EnumerateFiles(src, "*.*", SearchOption.AllDirectories)
            .Where(path => path.EndsWith(".razor", StringComparison.Ordinal) || path.EndsWith(".cs", StringComparison.Ordinal))
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Where(path => File.ReadAllText(path).Contains("RecentTripsList", StringComparison.Ordinal))
            .ToList();

        Assert.Empty(offenders);
    }

    // Docs (T096): the design system documents the dashboard and links both contracts.

    [Fact]
    public void Docs_TheDesignSystemHasADashboardSection_AndLinksBothContracts()
    {
        var doc = File.ReadAllText(Path.Combine(WebAssets.RepoRoot, "docs", "design", "design-system.md"));

        Assert.Matches(@"(?m)^## Dashboard", doc);
        Assert.Contains("specs/048-dashboard-now/contracts/dashboard-ui.md", doc, StringComparison.Ordinal);
        Assert.Contains("specs/048-dashboard-now/contracts/dashboard-summary-api.md", doc, StringComparison.Ordinal);
        Assert.True(File.Exists(Path.Combine(WebAssets.RepoRoot, "specs", "048-dashboard-now", "contracts", "dashboard-ui.md")));
        Assert.True(File.Exists(Path.Combine(WebAssets.RepoRoot, "specs", "048-dashboard-now", "contracts", "dashboard-summary-api.md")));
    }

    [Fact]
    public void Docs_TheUiQualityWorkflowWatchesTheDashboardContracts()
    {
        var workflow = File.ReadAllText(Path.Combine(WebAssets.RepoRoot, ".github", "workflows", "ui-quality.yml"));

        Assert.Contains("'specs/048-dashboard-now/contracts/**'", workflow, StringComparison.Ordinal);
        Assert.Contains("'specs/047-mobile-bottom-nav/contracts/**'", workflow, StringComparison.Ordinal);
    }

    // The visitor hero is the page's first block and the page has no header band, so it clears the fixed hamburger itself.

    [Fact]
    public void VisitorHero_ClearsTheHamburgerBelow992px_AndTheTopOfThePageFrom992px()
    {
        var rules = Parse(DashboardCss).Where(r => r.Selector == ".dash-hero").ToList();

        var below = rules.Where(r => r.Media == string.Empty && r.Body.Contains("margin-block:", StringComparison.Ordinal)).ToList();
        Assert.Single(below);
        Assert.Contains("var(--app-header-height", below[0].Body, StringComparison.Ordinal);

        var wide = rules.Single(r => r.Media == "@media (min-width: 992px)");
        Assert.Contains("margin-block-start: var(--tp-space-5)", wide.Body, StringComparison.Ordinal);
    }

    // Names and titles (FR-018): plain text clamped at two lines, never one clipped line.

    [Theory]
    [InlineData(".dash-now-name")]
    [InlineData(".dash-nextup-title")]
    [InlineData(".dash-rail-item .trip-card-name")]
    public void Names_WrapAndClampAtTwoLines(string selector)
    {
        var body = string.Join(' ', Parse(DashboardCss).Where(r => r.Selector == selector).Select(r => r.Body));

        Assert.Contains("-webkit-line-clamp: 2", body, StringComparison.Ordinal);
        Assert.Contains("line-clamp: 2", body, StringComparison.Ordinal);
        Assert.Contains("overflow: hidden", body, StringComparison.Ordinal);
        Assert.DoesNotContain("nowrap", body, StringComparison.Ordinal);
    }

    // Markup to sheet (T085): the markup, the stylesheet, and the contract name the same hooks.

    private static IEnumerable<string> DashboardMarkupFiles()
    {
        var dashboard = Path.Combine(WebAssets.WebRoot, "Components", "Dashboard");
        return Directory.EnumerateFiles(dashboard, "*.razor")
            .Append(Path.Combine(WebAssets.WebRoot, "Components", "Pages", "Home.razor"));
    }

    private static bool SheetDefines(string cssWithoutComments, string cssClass)
        => Regex.IsMatch(cssWithoutComments, @"\." + Regex.Escape(cssClass) + @"(?![\w-])");

    // Marker classes carry no style on purpose: the end-to-end tests and the component states select on them.
    private static readonly string[] MarkerClasses = ["dash-loaded", "dash-skeleton", "dash-now-empty", "dash-open", "dash-add"];

    [Fact]
    public void MarkupToSheet_EveryDashClassUsedInTheMarkupIsDefinedInTheStylesheet()
    {
        var sheet = StripComments(DashboardCss);
        var undefined = new SortedSet<string>(StringComparer.Ordinal);
        var used = new HashSet<string>(StringComparer.Ordinal);
        foreach (var file in DashboardMarkupFiles())
        {
            foreach (Match attribute in Regex.Matches(File.ReadAllText(file), @"\bclass=""(?<value>[^""]*)"""))
            {
                foreach (var token in attribute.Groups["value"].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                {
                    if (!token.StartsWith("dash-", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    used.Add(token);
                    if (!SheetDefines(sheet, token) && !MarkerClasses.Contains(token))
                    {
                        undefined.Add($"{Path.GetFileName(file)}: {token}");
                    }
                }
            }
        }

        Assert.Empty(undefined);
        // The allow-list cannot rot: every marker is still used in the markup and still unstyled.
        Assert.All(MarkerClasses, marker =>
        {
            Assert.Contains(marker, used);
            Assert.False(SheetDefines(sheet, marker), $"{marker} is styled now; remove it from MarkerClasses.");
        });
    }

    [Fact]
    public void MarkupToSheet_EveryHookNamedInTheContractSectionSevenExists()
    {
        var contract = File.ReadAllText(Path.Combine(WebAssets.RepoRoot, "specs", "048-dashboard-now", "contracts", "dashboard-ui.md"));
        var start = contract.IndexOf("## 7. CSS hooks and tokens", StringComparison.Ordinal);
        var end = contract.IndexOf("## 8. Behaviors", StringComparison.Ordinal);
        Assert.True(start >= 0 && end > start, "Section 7 of dashboard-ui.md was not found.");

        var named = Regex.Matches(contract[start..end], @"\.(?<name>dash-[a-z][a-z0-9-]*)")
            .Select(m => m.Groups["name"].Value)
            .Distinct()
            .ToList();
        Assert.NotEmpty(named);

        var sheet = StripComments(DashboardCss);
        Assert.All(named, name => Assert.True(SheetDefines(sheet, name), $"Section 7 names .{name}, which dashboard.css does not define."));
    }

    [Fact]
    public void MarkupToSheet_DashboardMarkupUsesNoAccentWarningRawColorOrInlineStyleExceptTheProgressProperty()
    {
        var styled = new List<string>();
        foreach (var file in DashboardMarkupFiles())
        {
            var text = File.ReadAllText(file);
            var name = Path.GetFileName(file);
            Assert.DoesNotContain("tp-accent", text, StringComparison.Ordinal);
            Assert.DoesNotContain("--tp-warning", text, StringComparison.Ordinal);
            Assert.DoesNotMatch(@"(?<![\w&])#[0-9a-fA-F]{3,8}\b|rgba?\(|hsla?\(", text);
            styled.AddRange(Regex.Matches(text, @"\sstyle=").Select(_ => name));
        }

        Assert.Equal(["NextTripCard.razor"], styled);
        var card = File.ReadAllText(Path.Combine(WebAssets.WebRoot, "Components", "Dashboard", "NextTripCard.razor"));
        Assert.Contains("--dash-progress", card, StringComparison.Ordinal);
    }
}
