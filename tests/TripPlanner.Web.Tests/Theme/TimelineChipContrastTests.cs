using Xunit;

namespace TripPlanner.Web.Tests.Theme;

/// <summary>
/// Feature 049 evidence (contracts/contrast-evidence.md): every timeline chip color, both themes, recomputed from
/// tokens.css and trip-surfaces.css so a token or rule change that drops a pair fails here and names it.
/// </summary>
public class TimelineChipContrastTests
{
    private static readonly IReadOnlyDictionary<string, (string Day, string Night)> Roles = WebAssets.LightDarkHexTokens();
    private static readonly IReadOnlyDictionary<string, string> Plain = WebAssets.PlainHexTokens();

    private static string Role(string name, bool night) => night ? Roles[name].Night : Roles[name].Day;

    /// <summary>The Day and Night percentages of a <c>light-dark(color-mix(... N% ...), color-mix(... M% ...))</c> token, read from tokens.css.</summary>
    private static (double Day, double Night) MixPercents(string token)
    {
        var declaration = System.Text.RegularExpressions.Regex.Match(
            WebAssets.TokensCss,
            @"--" + token + @":\s*light-dark\(\s*color-mix\(in srgb, var\(--[a-z-]+\) (?<day>\d+)%, var\(--[a-z-]+\)\),\s*color-mix\(in srgb, var\(--[a-z-]+\) (?<night>\d+)%");
        Assert.True(declaration.Success, $"tokens.css has no light-dark color-mix declaration for --{token}.");
        return (double.Parse(declaration.Groups["day"].Value, System.Globalization.CultureInfo.InvariantCulture) / 100,
            double.Parse(declaration.Groups["night"].Value, System.Globalization.CultureInfo.InvariantCulture) / 100);
    }

    private static IEnumerable<string> Colors() =>
        Plain.Keys.Where(k => k.StartsWith("tp-item-", StringComparison.Ordinal) && k != "tp-item-edge").Select(k => k["tp-item-".Length..]);

    private static string ChipFill(string color, bool night)
    {
        var (day, nightPercent) = MixPercents("tp-item-slate-chip");
        return Wcag.Mix(Plain[$"tp-item-{color}"], Role("tp-surface-raised", night), night ? nightPercent : day);
    }

    private static string Lane(bool night) => Role("tp-surface-raised", night);

    private static string Band(bool night)
    {
        var (day, nightPercent) = MixPercents("tp-timeline-band");
        return Wcag.Mix(Role("tp-primary", night), Role("tp-surface-raised", night), night ? nightPercent : day);
    }

    private static string Hover(bool night)
    {
        var (day, nightPercent) = MixPercents("tp-hover");
        return Wcag.Mix(Role("tp-primary", night), Role("tp-surface-raised", night), night ? nightPercent : day);
    }

    private static void AssertAll(IEnumerable<(string Pair, double Ratio, double Needs)> results)
    {
        var failures = results.Where(r => r.Ratio < r.Needs).Select(r => $"{r.Pair}: {r.Ratio:0.00} < {r.Needs}").ToList();
        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    [Fact]
    public void SixteenSwatches_AreCovered()
    {
        Assert.Equal(16, Colors().Count());
    }

    [Fact]
    public void ChipTitle_OutsideIconAndFocusRing_ClearTheirThresholds_OnEverySwatchFill_InBothThemes()
    {
        var results = new List<(string, double, double)>();
        foreach (var color in Colors())
        {
            foreach (var night in new[] { false, true })
            {
                var theme = night ? "Night" : "Day";
                var fill = ChipFill(color, night);
                results.Add(($"{color} {theme} text on fill", Wcag.Ratio(Role("tp-text", night), fill), 4.5));
                results.Add(($"{color} {theme} warning on fill", Wcag.Ratio(Role("tp-warning", night), fill), 3));
                results.Add(($"{color} {theme} focus on fill", Wcag.Ratio(Role("tp-focus", night), fill), 3));
            }
        }

        AssertAll(results);
    }

    [Fact]
    public void ChipBoundary_IsTheMutedTokenOnTheChipRule_AndClearsThreeToOneOnLaneAndBand_InBothThemes()
    {
        var surfaces = WebAssets.Css("trip-surfaces.css").Replace("\r\n", "\n");
        var rule = System.Text.RegularExpressions.Regex.Match(surfaces, @"\.ttl-item\s*\{(?<body>[^}]*)\}").Groups["body"].Value;
        var border = System.Text.RegularExpressions.Regex.Match(rule, @"(?<![-\w])border:\s*1px solid var\(--(?<token>[a-z-]+)\);");
        Assert.True(border.Success, "The chip has no 1px token border.");
        var token = border.Groups["token"].Value;
        Assert.Equal("tp-muted", token);

        var results = new List<(string, double, double)>();
        foreach (var night in new[] { false, true })
        {
            var theme = night ? "Night" : "Day";
            results.Add(($"{theme} chip border on lane", Wcag.Ratio(Role(token, night), Lane(night)), 3));
            results.Add(($"{theme} chip border on band", Wcag.Ratio(Role(token, night), Band(night)), 3));
            results.Add(($"{theme} hover border on lane", Wcag.Ratio(Role("tp-text", night), Lane(night)), 3));
            results.Add(($"{theme} hover border on band", Wcag.Ratio(Role("tp-text", night), Band(night)), 3));
        }

        AssertAll(results);
    }

    [Fact]
    public void TodayPill_ClearsItsThresholds_InBothThemes()
    {
        var results = new List<(string, double, double)>();
        foreach (var night in new[] { false, true })
        {
            var theme = night ? "Night" : "Day";
            results.Add(($"{theme} on-primary on primary", Wcag.Ratio(Role("tp-on-primary", night), Role("tp-primary", night)), 4.5));
            results.Add(($"{theme} text on primary-soft (today header)", Wcag.Ratio(Role("tp-text", night), Role("tp-primary-soft", night)), 4.5));
        }

        AssertAll(results);
    }

    [Fact]
    public void RowHoverTint_KeepsTextLinkAndMutedReadable_InBothThemes()
    {
        var results = new List<(string, double, double)>();
        foreach (var night in new[] { false, true })
        {
            var theme = night ? "Night" : "Day";
            foreach (var role in new[] { "tp-text", "tp-link", "tp-muted" })
            {
                results.Add(($"{theme} {role} on hover", Wcag.Ratio(Role(role, night), Hover(night)), 4.5));
            }
        }

        AssertAll(results);
    }

    [Fact]
    public void MapMarker_RingDotAndAttribution_ClearTheirThresholds_InBothThemes()
    {
        var results = new List<(string, double, double)>();
        foreach (var night in new[] { false, true })
        {
            var theme = night ? "Night" : "Day";
            results.Add(($"{theme} marker fill on ring", Wcag.Ratio(Role("tp-primary", night), Role("tp-surface-raised", night)), 3));
            results.Add(($"{theme} marker dot on fill", Wcag.Ratio(Role("tp-on-primary", night), Role("tp-primary", night)), 4.5));
            foreach (var tile in new[] { "#000000", "#808080", "#FFFFFF" })
            {
                var backing = Wcag.Mix(Role("tp-surface-raised", night), tile, 0.85);
                results.Add(($"{theme} attribution muted over {tile} tile", Wcag.Ratio(Role("tp-muted", night), backing), 4.5));
                results.Add(($"{theme} attribution link over {tile} tile", Wcag.Ratio(Role("tp-link", night), backing), 4.5));
            }
        }

        AssertAll(results);
    }

    [Fact]
    public void AttributionBacking_IsTheEightyFivePercentRaisedMixTheEvidenceAssumes()
    {
        var css = WebAssets.Css("trip-surfaces.css");
        Assert.Contains("color-mix(in srgb, var(--tp-surface-raised) 85%, transparent)", css, StringComparison.Ordinal);
    }
}
