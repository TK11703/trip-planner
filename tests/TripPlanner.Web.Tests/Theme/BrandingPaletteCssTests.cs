using System.Text.RegularExpressions;
using Xunit;

namespace TripPlanner.Web.Tests.Theme;

public class BrandingPaletteCssTests
{
    private static readonly string AppCss = WebAssets.Css("app.css");
    private static readonly string ComponentsCss = WebAssets.Css("components.css");

    [Fact]
    public void LightTheme_UsesDeepPacificPalette()
    {
        var tokens = WebAssets.LightDarkHexTokens();
        Assert.Equal("#0D5673", tokens["tp-primary"].Day);
        Assert.Equal("#F4F6F4", tokens["tp-page"].Day);
        Assert.Equal("#406B1F", tokens["tp-secondary"].Day);
        Assert.Equal("#FF8A1F", tokens["tp-accent"].Day);
        Assert.Equal("#0B57D0", tokens["tp-focus"].Day);
    }

    [Fact]
    public void DarkTheme_UsesDeepPacificPalette()
    {
        var tokens = WebAssets.LightDarkHexTokens();
        Assert.Equal("#4FBBD9", tokens["tp-primary"].Night);
        Assert.Equal("#07141A", tokens["tp-page"].Night);
        Assert.Equal("#A6CC6E", tokens["tp-secondary"].Night);
        Assert.Equal("#FF9A3D", tokens["tp-accent"].Night);
        Assert.Equal("#8AB4FF", tokens["tp-focus"].Night);
    }

    [Fact]
    public void LegacyPalettes_AreRemoved()
    {
        var all = AppCss + WebAssets.TokensCss;
        Assert.DoesNotContain("#2f6b4f", all, StringComparison.OrdinalIgnoreCase); // old explorer green
        Assert.DoesNotContain("#7dc79b", all, StringComparison.OrdinalIgnoreCase); // old dark explorer green
        Assert.DoesNotContain("#1f7a8c", all, StringComparison.OrdinalIgnoreCase); // pre-refinement teal
        Assert.DoesNotContain("#4fe0b5", all, StringComparison.OrdinalIgnoreCase); // pre-refinement mint
        Assert.DoesNotContain("#0E6E80", all, StringComparison.OrdinalIgnoreCase); // Atlas Day teal
        Assert.DoesNotContain("#3FCFAE", all, StringComparison.OrdinalIgnoreCase); // Atlas Night mint
        Assert.DoesNotContain("#4651C4", all, StringComparison.OrdinalIgnoreCase); // Atlas Day indigo
        Assert.DoesNotContain("#A0A8FF", all, StringComparison.OrdinalIgnoreCase); // Atlas Night indigo
        foreach (var coastline in new[]
        {
            "#0B5CAD", "#084A8C", "#0A4F96", "#6AB0FF", "#94C8FF", "#DDEAF8", "#14304F", // primary family
            "#E4572E", "#FF8A66", "#A3361A", // coral accent
            "#F8F6F1", "#EFEBE3", "#0B1520", "#0F1C2A", "#152638", "#1C3148", // surfaces
            "#10202E", "#EAF1F8", // text
            "#17726C", "#5CD1C7", // sea-green secondary
            "#5B2FC2", "#C9A8FF", // violet focus
            "#08141E", // navy scrim and ink
            "#1F6B4F", "#6CCB9C", "#F6F2E8", "#0F1A15", "#E3A21A", // Trailhead pine, stone, forest and marigold
        })
        {
            Assert.DoesNotContain(coastline, all, StringComparison.OrdinalIgnoreCase);
        }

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
            "css/dashboard.css",
            "css/list-pages.css",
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
}
