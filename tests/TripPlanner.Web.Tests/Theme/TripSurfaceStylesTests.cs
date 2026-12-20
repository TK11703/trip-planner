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
        var stacked = SurfacesCss.Split("@media screen and (max-width: 767.98px)")[1].Split("/* ===== Maps")[0];
        Assert.Contains("attr(data-label)", stacked);
        Assert.Contains("clip-path: inset(50%);", stacked);
        // Must out-rank the labelled-cell grid rule, or empty cells show a lone label.
        Assert.Contains("td[data-label]:not(:first-child):empty {\n        display: none;", stacked.Replace("\r\n", "\n"));

        var wide = SurfacesCss.Split("@media (min-width: 768px)")[1].Split("}")[0];
        Assert.Contains("min-width: 64rem;", wide);
    }
}
