namespace TripPlanner.Web.Tests.Theme;

/// <summary>
/// Feature 050 evidence: the color pairs of the list pages, both themes, recomputed from tokens.css and read from the
/// rule bodies of list-pages.css, so a token or rule change that drops a pair fails here and names it. Later phases
/// append their pairs to this class.
/// </summary>
public sealed class ListPagesContrastTests
{
    private static readonly IReadOnlyDictionary<string, (string Day, string Night)> Roles = WebAssets.LightDarkHexTokens();

    private static string Role(string name, bool night) => night ? Roles[name].Night : Roles[name].Day;

    /// <summary>The token a declaration names, for example <c>color: var(--tp-info)</c> gives <c>tp-info</c>.</summary>
    internal static string TokenOf(string body, string property)
    {
        var match = System.Text.RegularExpressions.Regex.Match(body, @"(?<![-\w])" + property + @":\s*var\(--(?<token>[a-z0-9-]+)\)");
        Assert.True(match.Success, $"The rule has no '{property}: var(--token)' declaration: {body}");
        return match.Groups["token"].Value;
    }

    internal static void AssertAll(IEnumerable<(string Pair, double Ratio, double Needs)> results)
    {
        var failures = results.Where(r => r.Ratio < r.Needs).Select(r => $"{r.Pair}: {r.Ratio:0.00} < {r.Needs}").ToList();
        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    [Fact]
    public void ListState_TextLinkAndIcons_ClearTheirThresholds_OnTheRaisedSurface_InBothThemes()
    {
        var surfaceToken = ListPagesStylesTests.Body(".tp-list-state", "@media screen");
        var surface = TokenOf(surfaceToken, "background");
        var text = TokenOf(surfaceToken, "color");
        var info = TokenOf(ListPagesStylesTests.Body(".tp-list-state > svg:first-child", "@media screen"), "color");
        var warning = TokenOf(ListPagesStylesTests.Body(".tp-list-state-warning > svg:first-child", "@media screen"), "color");
        var link = TokenOf(ListPagesStylesTests.Body(".tp-list-state a:not(.btn)", "@media screen"), "color");

        var results = new List<(string, double, double)>();
        foreach (var night in new[] { false, true })
        {
            var theme = night ? "Night" : "Day";
            var fill = Role(surface, night);
            results.Add(($"{theme} --{text} on --{surface}", Wcag.Ratio(Role(text, night), fill), 4.5));
            results.Add(($"{theme} --{link} on --{surface}", Wcag.Ratio(Role(link, night), fill), 4.5));
            results.Add(($"{theme} info icon --{info} on --{surface}", Wcag.Ratio(Role(info, night), fill), 3));
            results.Add(($"{theme} warning icon --{warning} on --{surface}", Wcag.Ratio(Role(warning, night), fill), 3));
        }

        AssertAll(results);
    }

    [Fact]
    public void Trips_DatePlaceholder_AndTheDisabledPagerPair_ClearTheirThresholds_InBothThemes()
    {
        // The placeholder color is the bridged secondary color (--tp-muted) on the raised filter card.
        Assert.Contains("--bs-secondary-color: var(--tp-muted);", WebAssets.Css("bootstrap-bridge.css"));
        var raised = TokenOf(ListPagesStylesTests.Body(".tp-list-state", "@media screen"), "background");
        var disabled = ListPagesStylesTests.Body(".trips-pager .btn.disabled", "@media screen");
        var surface = TokenOf(disabled, "background");

        var results = new List<(string, double, double)>();
        foreach (var night in new[] { false, true })
        {
            var theme = night ? "Night" : "Day";
            results.Add(($"{theme} date placeholder --tp-muted on --{raised}", Wcag.Ratio(Role("tp-muted", night), Role(raised, night)), 4.5));
            results.Add(($"{theme} pager --tp-muted on --{surface}", Wcag.Ratio(Role("tp-muted", night), Role(surface, night)), 4.5));
            results.Add(($"{theme} pager --tp-border-strong on --{surface}", Wcag.Ratio(Role("tp-border-strong", night), Role(surface, night)), 3));
        }

        AssertAll(results);
    }

    [Theory]
    [InlineData("success")]
    [InlineData("info")]
    [InlineData("warning")]
    public void Drafts_StatusTone_TextAndIcon_ClearTheirThresholds_OnTheSoftFill_InBothThemes(string tone)
    {
        // The pair is read from the rule body, so a changed rule is judged, not the pair the plan assumed.
        var rule = ListPagesStylesTests.Body($".draft-review-status[data-tone=\"{tone}\"]", "@media screen");
        var fill = TokenOf(rule, "background");
        var ink = TokenOf(rule, "color");

        var results = new List<(string, double, double)>();
        foreach (var night in new[] { false, true })
        {
            var theme = night ? "Night" : "Day";
            var ratio = Wcag.Ratio(Role(ink, night), Role(fill, night));
            results.Add(($"{theme} {tone} status text --{ink} on --{fill}", ratio, 4.5));
            results.Add(($"{theme} {tone} status icon --{ink} on --{fill}", ratio, 3));
        }

        AssertAll(results);
    }

    [Fact]
    public void Drafts_DisabledAdd_KeepsAReadableLabel_AndAVisibleBorder_InBothThemes()
    {
        var add = ListPagesStylesTests.Body(".draft-review-actions .btn-primary", "@media screen");
        var surface = TokenOf(add, "--bs-btn-disabled-bg");
        var ink = TokenOf(add, "--bs-btn-disabled-color");
        var border = TokenOf(add, "--bs-btn-disabled-border-color");

        var results = new List<(string, double, double)>();
        foreach (var night in new[] { false, true })
        {
            var theme = night ? "Night" : "Day";
            results.Add(($"{theme} disabled Add --{ink} on --{surface}", Wcag.Ratio(Role(ink, night), Role(surface, night)), 4.5));
            results.Add(($"{theme} disabled Add border --{border} on --{surface}", Wcag.Ratio(Role(border, night), Role(surface, night)), 3));
        }

        AssertAll(results);
    }

    /// <summary>The hover fill: <c>--tp-hover</c> is a Day and a Night mix of the primary into the raised surface, read from tokens.css.</summary>
    private static string HoverFill(bool night)
    {
        var declaration = System.Text.RegularExpressions.Regex.Match(
            WebAssets.TokensCss,
            @"--tp-hover:\s*light-dark\(\s*color-mix\(in srgb, var\(--tp-primary\) (?<day>\d+)%, var\(--tp-surface-raised\)\),\s*color-mix\(in srgb, var\(--tp-primary\) (?<night>\d+)%, var\(--tp-surface-raised\)\)");
        Assert.True(declaration.Success, "tokens.css has no light-dark color-mix declaration for --tp-hover.");
        var percent = double.Parse(declaration.Groups[night ? "night" : "day"].Value, System.Globalization.CultureInfo.InvariantCulture) / 100;
        return Wcag.Mix(Role("tp-primary", night), Role("tp-surface-raised", night), percent);
    }

    [Fact]
    public void Favorites_RowText_OnTheHoverAndSelectedFills_AndTheTabEdge_ClearTheirThresholds_InBothThemes()
    {
        // Both hover rules and the selected rule are read from list-pages.css, so a changed fill is judged.
        Assert.Contains("--bs-table-hover-bg: var(--tp-hover);", ListPagesStylesTests.Body(".favorites-table", "min-width: 768px"));
        Assert.Contains("background: var(--tp-hover);", ListPagesStylesTests.Body(
            ".favorites-table > tbody > tr:not(.table-active):hover", "max-width: 767.98px"));
        var selected = TokenOf(ListPagesStylesTests.Body(".favorites-table > tbody > tr.table-active", "max-width: 767.98px"), "background");
        Assert.Equal("tp-primary-soft", TokenOf(ListPagesStylesTests.Body(".favorites-table", "min-width: 768px"), "--bs-table-active-bg"));
        var edge = System.Text.RegularExpressions.Regex.Match(
            ListPagesStylesTests.Body(".favorites-tabs .nav-link[aria-current=\"page\"]", "@media screen"), @"var\(--(?<token>[a-z0-9-]+)\)").Groups["token"].Value;
        var caption = TokenOf(ListPagesStylesTests.Body(".favorites-table > tbody > tr > td[data-label]:nth-child(n+4)", "max-width: 767.98px"), "color");
        var raised = "tp-surface-raised";

        var results = new List<(string, double, double)>();
        foreach (var night in new[] { false, true })
        {
            var theme = night ? "Night" : "Day";
            var hover = HoverFill(night);
            foreach (var ink in new[] { "tp-text", "tp-muted", "tp-link" })
            {
                results.Add(($"{theme} --{ink} on the --tp-hover mix", Wcag.Ratio(Role(ink, night), hover), 4.5));
            }

            results.Add(($"{theme} --tp-text on --{selected} (selected row)", Wcag.Ratio(Role("tp-text", night), Role(selected, night)), 4.5));
            results.Add(($"{theme} tab edge --{edge} on --tp-page", Wcag.Ratio(Role(edge, night), Role("tp-page", night)), 3));
            results.Add(($"{theme} caption --{caption} on --{raised}", Wcag.Ratio(Role(caption, night), Role(raised, night)), 4.5));
        }

        AssertAll(results);
    }

    [Theory]
    [InlineData("success")]
    [InlineData("danger")]
    [InlineData("warning")]
    public void History_StatusBadge_TextAndIcon_ClearTheirThresholds_OnTheirSoftFill_InBothThemes(string tone)
    {
        // The existing badge pairs are read from components.css (they are not edited by this feature).
        var rule = DashboardStylesTests.Parse(WebAssets.Css("components.css"))
            .Single(r => r.Selector == $".badge.tp-badge-{tone}");
        var body = ListPagesStylesTests.Squash(rule.Body);
        var fill = TokenOf(body, "background-color");
        var ink = TokenOf(body, "color");

        var results = new List<(string, double, double)>();
        foreach (var night in new[] { false, true })
        {
            var theme = night ? "Night" : "Day";
            var ratio = Wcag.Ratio(Role(ink, night), Role(fill, night));
            results.Add(($"{theme} {tone} badge text --{ink} on --{fill}", ratio, 4.5));
            results.Add(($"{theme} {tone} badge icon --{ink} on --{fill}", ratio, 3));
        }

        AssertAll(results);
    }

    [Fact]
    public void History_TableText_CaptionsAndHeader_ClearTheirThresholds_OnTheirSurfaces_InBothThemes()
    {
        Assert.Contains("--bs-table-hover-bg: var(--tp-hover);", ListPagesStylesTests.Body(".inbox-history-table", "min-width: 768px"));
        Assert.Contains("background: var(--tp-hover);", ListPagesStylesTests.Body(".inbox-history-table > tbody > tr:hover", "max-width: 767.98px"));
        var card = TokenOf(ListPagesStylesTests.Body(".inbox-history-table > tbody > tr", "max-width: 767.98px"), "background");
        var header = TokenOf(ListPagesStylesTests.Body(".inbox-history-table > thead > tr > th", "min-width: 768px"), "background");
        var headerInk = TokenOf(ListPagesStylesTests.Body(".inbox-history-table > thead > tr > th", "min-width: 768px"), "color");
        var caption = TokenOf(ListPagesStylesTests.Body(".inbox-history-table > tbody > tr > td[data-label]::before", "max-width: 767.98px"), "color");

        var results = new List<(string, double, double)>();
        foreach (var night in new[] { false, true })
        {
            var theme = night ? "Night" : "Day";
            var hover = HoverFill(night);
            foreach (var ink in new[] { "tp-text", "tp-muted", "tp-link" })
            {
                results.Add(($"{theme} --{ink} on the --tp-hover mix", Wcag.Ratio(Role(ink, night), hover), 4.5));
            }

            results.Add(($"{theme} --tp-text on --{card} (stacked card)", Wcag.Ratio(Role("tp-text", night), Role(card, night)), 4.5));
            results.Add(($"{theme} header --{headerInk} on --{header}", Wcag.Ratio(Role(headerInk, night), Role(header, night)), 4.5));
            results.Add(($"{theme} caption --{caption} on --{card}", Wcag.Ratio(Role(caption, night), Role(card, night)), 4.5));
            results.Add(($"{theme} caption --{caption} on the --tp-hover mix", Wcag.Ratio(Role(caption, night), hover), 4.5));
        }

        AssertAll(results);
    }
}
