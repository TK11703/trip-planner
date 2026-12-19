using System.Text.RegularExpressions;
using Xunit;

namespace TripPlanner.Web.Tests.Theme;

/// <summary>
/// Constitution Principle VI covers brand assets: inline SVG reads tokens, and the standalone favicon
/// may carry hex only when every value equals a palette value from the 041 contract.
/// </summary>
public class BrandAssetColorTests
{
    private static readonly Regex Hex = new(@"#[0-9A-Fa-f]{6}\b", RegexOptions.Compiled);

    private static string BrandDir => Path.Combine(WebAssets.WebRoot, "wwwroot", "img", "brand");

    private static string ContractPath => Path.Combine(
        WebAssets.RepoRoot, "specs", "041-brand-identity-palette", "contracts", "color-palettes.md");

    private static HashSet<string> ContractColors() =>
        Hex.Matches(File.ReadAllText(ContractPath)).Select(m => m.Value.ToUpperInvariant()).ToHashSet();

    private static IEnumerable<string> BrandSvgs() => Directory.EnumerateFiles(BrandDir, "*.svg");

    [Fact]
    public void EveryBrandSvgColor_IsAPaletteValue()
    {
        var palette = ContractColors();
        var violations = new List<string>();
        foreach (var file in BrandSvgs())
        {
            foreach (Match m in Hex.Matches(File.ReadAllText(file)))
            {
                if (!palette.Contains(m.Value.ToUpperInvariant()))
                {
                    violations.Add($"{Path.GetFileName(file)}: {m.Value}");
                }
            }
        }

        Assert.True(violations.Count == 0, "Brand SVG colors must equal contract values:" + Environment.NewLine + string.Join(Environment.NewLine, violations));
    }

    [Fact]
    public void Favicon_SwitchesBetweenDayAndNightTokenValues()
    {
        var svg = File.ReadAllText(Path.Combine(BrandDir, "trip-planner-favicon.svg"));
        Assert.Contains("prefers-color-scheme: dark", svg);

        var tokens = WebAssets.LightDarkHexTokens();
        var expected = new[] { "tp-primary", "tp-on-primary", "tp-accent" }
            .SelectMany(name => new[] { tokens[name].Day, tokens[name].Night })
            .ToHashSet();
        var actual = Hex.Matches(svg).Select(m => m.Value.ToUpperInvariant()).ToHashSet();

        Assert.Equal(expected.OrderBy(v => v), actual.OrderBy(v => v));
    }

    [Fact]
    public void BrandMark_UsesCurrentColorAndTokensOnly()
    {
        var razor = File.ReadAllText(Path.Combine(WebAssets.WebRoot, "Components", "Shared", "BrandMark.razor"));
        Assert.Matches(@"stroke=""currentColor""", razor);
        Assert.DoesNotMatch(Hex, razor);
        Assert.DoesNotContain("linearGradient", razor);
        Assert.DoesNotContain("brand-globe", razor);
    }

    [Fact]
    public void EveryBrandSvg_IsReferencedByTheApplication()
    {
        var sources = Directory.EnumerateFiles(WebAssets.WebRoot, "*.*", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")
                        && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                        && !f.Contains($"{Path.DirectorySeparatorChar}lib{Path.DirectorySeparatorChar}")
                        && (f.EndsWith(".razor", StringComparison.Ordinal) || f.EndsWith(".css", StringComparison.Ordinal) || f.EndsWith(".cs", StringComparison.Ordinal)))
            .Select(File.ReadAllText)
            .ToList();

        foreach (var svg in BrandSvgs().Select(Path.GetFileName))
        {
            Assert.True(sources.Any(text => text.Contains(svg!, StringComparison.Ordinal)), $"{svg} is not referenced; delete it or use it.");
        }
    }
}
