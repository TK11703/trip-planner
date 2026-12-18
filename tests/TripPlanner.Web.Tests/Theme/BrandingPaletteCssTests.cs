using System.Text.RegularExpressions;
using Xunit;

namespace TripPlanner.Web.Tests.Theme;

public class BrandingPaletteCssTests
{
    private static readonly string AppCss = WebAssets.Css("app.css");
    private static readonly string ComponentsCss = WebAssets.Css("components.css");

    [Fact]
    public void LightTheme_UsesRefinedTealPalette()
    {
        var tokens = WebAssets.LightDarkHexTokens();
        Assert.Equal("#0E6E80", tokens["tp-primary"].Day);
        Assert.Equal("#F5F8F9", tokens["tp-page"].Day);
        Assert.Equal("#4651C4", tokens["tp-secondary"].Day);
    }

    [Fact]
    public void DarkTheme_UsesNightPalette()
    {
        var tokens = WebAssets.LightDarkHexTokens();
        Assert.Equal("#3FCFAE", tokens["tp-primary"].Night);
        Assert.Equal("#0B1117", tokens["tp-page"].Night);
        Assert.Equal("#A0A8FF", tokens["tp-secondary"].Night);
    }

    [Fact]
    public void LegacyPalettes_AreRemoved()
    {
        var all = AppCss + WebAssets.TokensCss;
        Assert.DoesNotContain("#2f6b4f", all, StringComparison.OrdinalIgnoreCase); // old explorer green
        Assert.DoesNotContain("#7dc79b", all, StringComparison.OrdinalIgnoreCase); // old dark explorer green
        Assert.DoesNotContain("#1f7a8c", all, StringComparison.OrdinalIgnoreCase); // pre-refinement teal
        Assert.DoesNotContain("#4fe0b5", all, StringComparison.OrdinalIgnoreCase); // pre-refinement mint
        Assert.DoesNotContain("explorer-compass", all);
        Assert.DoesNotContain("hero-adventure", all);
    }

    [Fact]
    public void StarterTemplateStylesheet_IsGone()
    {
        Assert.False(File.Exists(Path.Combine(WebAssets.WebRoot, "wwwroot", "app.css")));
        var app = File.ReadAllText(Path.Combine(WebAssets.WebRoot, "Components", "App.razor"));
        Assert.DoesNotContain("Assets[\"app.css\"]", app);
    }

    [Fact]
    public void StylesheetsLoadInTheDocumentedOrder()
    {
        var app = File.ReadAllText(Path.Combine(WebAssets.WebRoot, "Components", "App.razor"));
        var order = new[]
        {
            "lib/bootstrap/dist/css/bootstrap.min.css",
            "css/tokens.css",
            "css/bootstrap-bridge.css",
            "css/base.css",
            "css/components.css",
            "css/trip-surfaces.css",
            "css/app.css",
            "TripPlanner.Web.styles.css"
        };
        var positions = order.Select(o => app.IndexOf(o, StringComparison.Ordinal)).ToArray();
        Assert.DoesNotContain(-1, positions);
        Assert.Equal(positions.OrderBy(p => p), positions);
    }

    [Fact]
    public void TableCards_UseSharedThemeSurfacesAndTransparentTableBackgrounds()
    {
        var card = Regex.Match(ComponentsCss, @"\.tp-table-card\s*\{(?<body>.*?)\}", RegexOptions.Singleline);
        var header = Regex.Match(ComponentsCss, @"\.tp-table-card > \.card-header\s*\{(?<body>.*?)\}", RegexOptions.Singleline);
        var table = Regex.Match(ComponentsCss, @"\.tp-card-table\s*\{(?<body>.*?)\}", RegexOptions.Singleline);

        Assert.Contains("background: var(--tp-surface-raised);", card.Groups["body"].Value);
        Assert.Contains("border: 1px solid var(--tp-border);", card.Groups["body"].Value);
        Assert.Contains("background: var(--tp-surface);", header.Groups["body"].Value);
        Assert.Contains("border-bottom: 1px solid var(--tp-border);", header.Groups["body"].Value);
        Assert.Contains("--bs-table-bg: transparent;", table.Groups["body"].Value);
    }

    [Fact]
    public void Tokens_DeclareColorSchemeForEveryMode()
    {
        var tokens = WebAssets.TokensCss;
        Assert.Contains("color-scheme: light dark;", tokens);
        Assert.Matches(@"\[data-theme-mode=""light""\]\s*\{\s*color-scheme: light;", tokens);
        Assert.Matches(@"\[data-theme-mode=""dark""\]\s*\{\s*color-scheme: dark;", tokens);
    }

    [Fact]
    public void FontStack_IsSystemUi_WithNoWebFontDownload()
    {
        Assert.Matches(@"--tp-font-sans:\s*system-ui", WebAssets.TokensCss);
        Assert.DoesNotContain("@font-face", AppCss + WebAssets.TokensCss + WebAssets.Css("base.css"));
        Assert.DoesNotContain("fonts.googleapis", AppCss + WebAssets.TokensCss);
    }
}
