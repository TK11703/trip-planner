using System.Text.RegularExpressions;
using Xunit;

namespace TripPlanner.Web.Tests.Theme;

/// <summary>
/// The Trailhead chrome contains no pink or purple (FR-004). Item swatches are user data colors and are exempt.
/// </summary>
public class PaletteHueTests
{
    private const double MinSaturation = 0.10;
    private const double BandStart = 255;
    private const double BandEnd = 345;

    private static readonly Regex HexLiteral = new(@"#(?<rgb>[0-9A-Fa-f]{6})(?:[0-9A-Fa-f]{2})?\b", RegexOptions.Compiled);

    private static bool IsInForbiddenBand(string rgbHex)
    {
        var (hue, saturation, _) = Wcag.Hsl(rgbHex);
        return saturation >= MinSaturation && hue >= BandStart && hue <= BandEnd;
    }

    private static List<string> FindViolations(string css)
    {
        var withoutComments = Regex.Replace(css, @"/\*.*?\*/", string.Empty, RegexOptions.Singleline);
        var violations = new List<string>();
        foreach (var line in withoutComments.Split('\n'))
        {
            var trimmed = line.Trim();
            var name = Regex.Match(trimmed, @"^(?<name>--[a-z0-9-]+)\s*:");
            if (name.Success && name.Groups["name"].Value.StartsWith("--tp-item-", StringComparison.Ordinal))
            {
                continue;
            }

            foreach (Match m in HexLiteral.Matches(trimmed))
            {
                var rgb = "#" + m.Groups["rgb"].Value.ToUpperInvariant();
                if (IsInForbiddenBand(rgb))
                {
                    var (hue, saturation, _) = Wcag.Hsl(rgb);
                    var token = name.Success ? name.Groups["name"].Value : "(continuation line)";
                    violations.Add($"{token}: {m.Value} has hue {hue:0}° at {saturation:P0} saturation (pink/purple band {BandStart}-{BandEnd}°)");
                }
            }
        }

        return violations;
    }

    [Fact]
    public void NonItemColorLiterals_AreNeverPinkOrPurple()
    {
        var violations = FindViolations(WebAssets.TokensCss);
        Assert.True(violations.Count == 0, "Pink or purple values outside item swatches:" + Environment.NewLine + string.Join(Environment.NewLine, violations));
    }

    [Fact]
    public void Scanner_FlagsAKnownVioletValue_ButExemptsItemSwatches()
    {
        Assert.NotEmpty(FindViolations("--tp-focus: light-dark(#5B2FC2, #C9A8FF);"));
        Assert.NotEmpty(FindViolations("--tp-accent: #EC4899;"));
        Assert.Empty(FindViolations("--tp-item-purple: #7C3AED;"));
        Assert.Empty(FindViolations("--tp-focus: light-dark(#0B57D0, #8AB4FF);"));
    }
}
