using System.Text.RegularExpressions;
using Xunit;

namespace TripPlanner.Web.Tests.Theme;

/// <summary>Guards the shared component rules in components.css (feature 037).</summary>
public class ComponentStylesTests
{
    private static readonly string ComponentsCss = WebAssets.Css("components.css");

    private static string Rule(string css, string selector)
    {
        var pattern = Regex.Escape(selector).Replace("\\n", @"\r?\n") + @"\s*\{(?<body>[^}]*)\}";
        var match = Regex.Match(css, pattern);
        Assert.True(match.Success, $"Selector '{selector}' was not found.");
        return match.Groups["body"].Value;
    }

    private static string Token(string body, string property)
    {
        var match = Regex.Match(body, property + @":\s*var\(--(?<token>[a-z0-9-]+)\)");
        Assert.True(match.Success, $"Property '{property}' does not use a token in: {body}");
        return match.Groups["token"].Value;
    }

    [Theory]
    [InlineData("primary")]
    [InlineData("neutral")]
    [InlineData("success")]
    [InlineData("warning")]
    [InlineData("danger")]
    [InlineData("info")]
    [InlineData("inverse")]
    public void BadgeVariant_MeetsTextContrast_InBothThemes(string variant)
    {
        var body = Rule(ComponentsCss, $".badge.tp-badge-{variant}");
        var background = Token(body, "background-color");
        var foreground = Token(body, @"(?<![-a-z])color");
        var tokens = WebAssets.LightDarkHexTokens();

        foreach (var night in new[] { false, true })
        {
            var fg = night ? tokens[foreground].Night : tokens[foreground].Day;
            var bg = night ? tokens[background].Night : tokens[background].Day;
            var ratio = Wcag.Ratio(fg, bg);
            Assert.True(ratio >= 4.5, $"{variant} badge in {(night ? "night" : "day")}: {fg} on {bg} is {ratio:0.00}:1.");
        }
    }

    [Fact]
    public void CardHeadersAndFooters_FollowTheCardRadius_SoNestedCardsHaveConnectedCorners()
    {
        var bridge = WebAssets.Css("bootstrap-bridge.css");
        Assert.Contains("--bs-card-border-radius: var(--tp-radius-lg);", bridge);
        Assert.Contains("--bs-card-inner-border-radius: calc(var(--tp-radius-lg)", bridge);
    }

    [Fact]
    public void ValidationMessage_ShowsAnIconBesideTheText_SoStateIsNotColorAlone()
    {
        Assert.Contains("color: var(--tp-danger);", Rule(ComponentsCss, ".validation-message"));
        var icon = Rule(ComponentsCss, ".validation-message::before");
        Assert.Contains("background-color: currentColor;", icon);
        Assert.Contains("mask:", icon);
    }

    [Fact]
    public void InvalidFields_UseABorderNotOnlyAnOutline()
    {
        Assert.Contains("border-color: var(--tp-danger);", Rule(ComponentsCss, ".form-control.invalid,\n.form-select.invalid,\n.form-check-input.invalid"));
        Assert.DoesNotContain(".validation-message", WebAssets.Css("base.css"));
    }

    [Fact]
    public void IconButtons_KeepA44PixelTarget()
    {
        var body = Rule(ComponentsCss, ".btn:has(> svg)");
        Assert.Contains("min-width: var(--tp-target-min);", body);
        Assert.Contains("min-height: var(--tp-target-min);", body);
    }

    [Fact]
    public void NoBootstrapTextBgBadges_RemainInRazorMarkup()
    {
        var files = Directory.EnumerateFiles(Path.Combine(WebAssets.WebRoot, "Components"), "*.razor", SearchOption.AllDirectories);
        var offenders = files.Where(f => File.ReadAllText(f).Contains("text-bg-", StringComparison.Ordinal)).ToList();
        Assert.Empty(offenders);
    }

    [Fact]
    public void OverlayLists_GetTheirElevationFromTokens_NotShadowSm()
    {
        var files = Directory.EnumerateFiles(Path.Combine(WebAssets.WebRoot, "Components"), "*.razor", SearchOption.AllDirectories);
        foreach (var file in files)
        {
            var text = File.ReadAllText(file);
            Assert.DoesNotMatch(@"(tp-option-list|tp-place-suggestions|item-color-options)[^""]*shadow-sm", text);
        }

        Assert.Contains("box-shadow: var(--tp-shadow-overlay);", Rule(ComponentsCss, ".tp-option-list,\n.tp-place-suggestions"));
    }

    [Fact]
    public void RadiiAndShadows_InAppStylesheets_UseTokens()
    {
        var sources = new[] { WebAssets.Css("app.css"), ComponentsCss }
            .Concat(Directory.EnumerateFiles(Path.Combine(WebAssets.WebRoot, "Components"), "*.razor.css", SearchOption.AllDirectories).Select(File.ReadAllText));

        foreach (var css in sources)
        {
            var radii = Regex.Matches(css, @"(?<![-a-z])border-radius:\s*(?<value>[^;]+);");
            foreach (Match m in radii)
            {
                var value = m.Groups["value"].Value;
                Assert.True(
                    value.Contains("var(--", StringComparison.Ordinal) || value is "0" or "50%" or "inherit" or "0 0 0 0",
                    $"border-radius '{value}' must use a --tp-radius token.");
            }
        }
    }
}
