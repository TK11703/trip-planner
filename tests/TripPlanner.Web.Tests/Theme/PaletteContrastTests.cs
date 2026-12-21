using Xunit;

namespace TripPlanner.Web.Tests.Theme;

/// <summary>
/// Enforces the pairs documented in specs/046-trailhead-identity/contracts/color-palettes.md:
/// 4.5:1 for text, 3:1 for non-text UI and focus, in both themes.
/// </summary>
public class PaletteContrastTests
{
    // foreground token, background token, minimum ratio
    public static TheoryData<string, string, double> Pairs => new()
    {
        { "text", "page", 4.5 }, { "text", "surface-raised", 4.5 }, { "text", "surface", 4.5 }, { "text", "surface-overlay", 4.5 },
        { "muted", "page", 4.5 }, { "muted", "surface-raised", 4.5 }, { "muted", "surface", 4.5 },
        { "subtle", "surface-raised", 4.5 }, { "subtle", "surface", 4.5 },
        { "link", "surface-raised", 4.5 }, { "link", "page", 4.5 }, { "link", "surface", 4.5 },
        { "link", "surface-overlay", 4.5 }, { "muted", "surface-overlay", 4.5 },
        { "on-primary", "primary", 4.5 }, { "on-primary", "primary-hover", 4.5 },
        { "link", "primary-soft", 4.5 }, { "text", "primary-soft", 4.5 }, { "muted", "primary-soft", 4.5 },
        { "secondary", "surface-raised", 4.5 }, { "secondary", "secondary-soft", 4.5 }, { "on-secondary", "secondary", 4.5 },
        { "accent-text", "surface-raised", 4.5 }, { "on-accent", "accent", 4.5 },
        { "success", "surface-raised", 4.5 }, { "success", "success-soft", 4.5 }, { "on-success", "success", 4.5 },
        { "warning", "surface-raised", 4.5 }, { "warning", "warning-soft", 4.5 }, { "on-warning", "warning", 4.5 },
        { "danger", "surface-raised", 4.5 }, { "danger", "danger-soft", 4.5 }, { "on-danger", "danger", 4.5 },
        { "info", "surface-raised", 4.5 }, { "info", "info-soft", 4.5 },
        { "border-strong", "surface-raised", 3.0 }, { "border-strong", "page", 3.0 }, { "border-strong", "surface", 3.0 },
        { "primary", "surface-raised", 3.0 }, { "primary", "page", 3.0 }, { "primary", "primary-soft", 3.0 }, { "primary", "surface", 3.0 },
        { "focus", "page", 3.0 }, { "focus", "surface-raised", 3.0 }, { "focus", "surface", 3.0 }
    };

    private static string Pick((string Day, string Night) value, bool night) => night ? value.Night : value.Day;

    [Theory]
    [MemberData(nameof(Pairs))]
    public void DocumentedPair_MeetsItsThreshold_InBothThemes(string foreground, string background, double minimum)
    {
        var tokens = WebAssets.LightDarkHexTokens();
        foreach (var night in new[] { false, true })
        {
            var fg = Pick(tokens[$"tp-{foreground}"], night);
            var bg = Pick(tokens[$"tp-{background}"], night);
            var ratio = Wcag.Ratio(fg, bg);
            Assert.True(
                ratio >= minimum,
                $"{(night ? "Trailhead Night" : "Trailhead Day")}: --tp-{foreground} {fg} on --tp-{background} {bg} is {ratio:0.00}:1, below {minimum}:1.");
        }
    }

    [Fact]
    public void EveryItemColor_HasReadableTitleText_OnItsTintedChip_InBothThemes()
    {
        var plain = WebAssets.PlainHexTokens();
        var tokens = WebAssets.LightDarkHexTokens();
        var swatches = plain.Where(p => p.Key.StartsWith("tp-item-", StringComparison.Ordinal) && !p.Key.EndsWith("-chip", StringComparison.Ordinal) && p.Key != "tp-item-edge").ToList();
        Assert.Equal(16, swatches.Count);

        foreach (var (name, swatch) in swatches)
        {
            var dayChip = Wcag.Mix(swatch, tokens["tp-surface-raised"].Day, 0.18);
            var nightChip = Wcag.Mix(swatch, tokens["tp-surface-raised"].Night, 0.22);
            Assert.True(Wcag.Ratio(tokens["tp-text"].Day, dayChip) >= 4.5, $"{name} Day chip {dayChip}");
            Assert.True(Wcag.Ratio(tokens["tp-text"].Night, nightChip) >= 4.5, $"{name} Night chip {nightChip}");
        }
    }

    [Fact]
    public void Tokens_DefineBothPalettesForEveryRole()
    {
        var tokens = WebAssets.LightDarkHexTokens();
        foreach (var role in new[]
        {
            "page", "surface", "surface-raised", "surface-overlay", "text", "muted", "subtle", "border", "border-strong",
            "primary", "primary-hover", "primary-soft", "on-primary", "link", "secondary", "secondary-soft", "on-secondary",
            "accent", "on-accent", "accent-text", "success", "on-success", "success-soft", "warning", "on-warning", "warning-soft", "danger", "danger-soft",
            "on-danger", "info", "info-soft", "focus"
        })
        {
            Assert.True(tokens.ContainsKey($"tp-{role}"), $"--tp-{role} must be declared as light-dark(day, night).");
            Assert.NotEqual(string.Empty, tokens[$"tp-{role}"].Day);
        }
    }
}
