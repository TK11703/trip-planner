using System.Text.RegularExpressions;
using Xunit;

namespace TripPlanner.Web.Tests.Theme;

/// <summary>Guards trip-surfaces.css (feature 038): chip colors, stacked table, map theming.</summary>
public class TripSurfaceStylesTests
{
    private static readonly string SurfacesCss = WebAssets.Css("trip-surfaces.css");

    [Fact]
    public void EveryItemColor_HasAChipClass_ThatMapsToItsTokens()
    {
        var plain = WebAssets.PlainHexTokens();
        var colors = plain.Keys
            .Where(k => k.StartsWith("tp-item-", StringComparison.Ordinal) && k != "tp-item-edge")
            .Select(k => k["tp-item-".Length..])
            .ToList();
        Assert.Equal(16, colors.Count);

        foreach (var color in colors)
        {
            Assert.Matches(
                $@"\.tp-item-{color}\s*\{{\s*--tp-item:\s*var\(--tp-item-{color}\);\s*--tp-item-bg:\s*var\(--tp-item-{color}-chip\);\s*\}}",
                SurfacesCss);
        }
    }

    [Fact]
    public void TimelineChip_UsesBorderAndTextTokens_WithNoBrightnessFilter()
    {
        var match = Regex.Match(SurfacesCss, @"\.ttl-item\s*\{(?<body>[^}]*)\}");
        Assert.True(match.Success);
        var body = match.Groups["body"].Value;
        Assert.Contains("background: var(--tp-item-bg", body);
        Assert.Contains("color: var(--tp-text);", body);
        Assert.Contains("border-inline-start: 4px solid var(--tp-item", body);
        Assert.DoesNotContain("filter", SurfacesCss.Split(".ttl-item:hover")[1].Split('}')[0]);
    }

    [Fact]
    public void OldChipRules_AreGoneFromAppCss()
    {
        var app = WebAssets.Css("app.css");
        Assert.DoesNotContain(".ttl-item {", app);
        Assert.DoesNotContain("brightness(1.05)", app);
    }

    [Fact]
    public void MapTileFilter_IsDefinedPerResolvedTheme_AndAppliedOnlyToTheTilePane()
    {
        var tokens = WebAssets.TokensCss;
        Assert.Matches(@"\[data-bs-theme=""light""\]\s*\{[^}]*--tp-map-tile-filter:\s*sepia\(\.15\) saturate\(\.9\);", tokens);
        Assert.Matches(@"\[data-bs-theme=""dark""\]\s*\{[^}]*--tp-map-tile-filter:\s*invert\(1\)", tokens);

        var filters = Regex.Matches(SurfacesCss, @"(?<selector>[^{}]+)\{[^}]*\bfilter:");
        var selector = Assert.Single(filters).Groups["selector"].Value.Trim();
        Assert.EndsWith(".leaflet-container .leaflet-tile-pane", selector);
    }

    [Fact]
    public void LeafletPopupsAndControls_UseThemeTokens()
    {
        Assert.Contains("background: var(--tp-surface-overlay);", SurfacesCss);
        Assert.Contains("background-color: var(--tp-surface-raised);", SurfacesCss);
        Assert.DoesNotContain("!important", SurfacesCss);
    }

    [Fact]
    public void StackedTable_OnlyAppliesBelowTheTabletBreakpoint_AndKeepsHeadersAccessible()
    {
        var stackedMatch = Regex.Match(SurfacesCss.Replace("\r\n", "\n"), @"@media screen and \(max-width: 767\.98px\)\s*\{(?<body>.*?)\n\}\n", RegexOptions.Singleline);
        Assert.True(stackedMatch.Success, "The stacked-table media block is missing.");
        var stacked = stackedMatch.Groups["body"].Value;
        Assert.Contains("attr(data-label)", stacked);
        Assert.Contains("attr(data-label) / \"\"", stacked);
        Assert.Contains("clip-path: inset(50%);", stacked);
        // The empty cell stays in the accessibility tree (display: none would shift later cells under the wrong header),
        // and the rule must out-rank the labelled-cell grid rule or empty cells show a lone label.
        var normalized = stacked;
        Assert.DoesNotContain(":empty {\n        display: none;", normalized);
        Assert.Contains("td[data-label]:not(:first-child):empty {\n        display: block;\n        padding: 0;", normalized);
        Assert.Contains("td[data-label]:not(:first-child):empty::before {\n        content: none;", normalized);
        Assert.True(
            normalized.LastIndexOf(":empty {", StringComparison.Ordinal) > normalized.IndexOf("display: grid;", StringComparison.Ordinal),
            "The empty-cell rule must come after the grid rule.");

        var wide = SurfacesCss.Split("@media (min-width: 768px)")[1].Split("}")[0];
        Assert.Contains("min-width: 43rem;", wide);
    }
}
