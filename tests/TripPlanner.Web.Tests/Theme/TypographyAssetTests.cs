using System.Text.RegularExpressions;
using Xunit;

namespace TripPlanner.Web.Tests.Theme;

/// <summary>
/// Trailhead typography (specs/046-trailhead-identity/contracts/typography-shape-assets.md): two self-hosted
/// families with a system-font fallback, bounded payload, one literal-URL preload, and no remote font origin.
/// </summary>
public class TypographyAssetTests
{
    private const string PreloadedFile = "bricolage-grotesque-latin-wght-normal.woff2";
    private const int PreloadBudgetBytes = 80 * 1024;
    private const int TotalFontBudgetBytes = 250 * 1024;

    private static string FontsDir => Path.Combine(WebAssets.WebRoot, "wwwroot", "fonts");

    private static string BaseCss => WebAssets.Css("base.css");

    private static string AppRazor => File.ReadAllText(Path.Combine(WebAssets.WebRoot, "Components", "App.razor"));

    private static List<string> FontFaceBlocks(string css) =>
        Regex.Matches(css, @"@font-face\s*\{(?<body>[^}]*)\}").Select(m => m.Groups["body"].Value).ToList();

    private static IEnumerable<string> WebStylesheets()
    {
        var css = Directory.EnumerateFiles(Path.Combine(WebAssets.WebRoot, "wwwroot", "css"), "*.css");
        var scoped = Directory.EnumerateFiles(Path.Combine(WebAssets.WebRoot, "Components"), "*.razor.css", SearchOption.AllDirectories);
        return css.Concat(scoped);
    }

    [Fact]
    public void FontTokens_EndInTheSystemFallbackStack()
    {
        var tokens = WebAssets.TokensCss;
        Assert.Matches(@"--tp-font-system:\s*system-ui,", tokens);
        Assert.Matches(@"--tp-font-system:[^;]*sans-serif", tokens);
        Assert.Matches(@"--tp-font-sans:\s*""Trip Planner Zero"",\s*""Atkinson Hyperlegible"",\s*var\(--tp-font-system\);", tokens);
        Assert.Matches(@"--tp-font-display:\s*""Bricolage Grotesque"",\s*var\(--tp-font-system\);", tokens);
    }

    [Fact]
    public void BaseCss_DeclaresExactlyTheSevenFontFaces_AllWithFontDisplaySwap()
    {
        var blocks = FontFaceBlocks(BaseCss);
        Assert.Equal(7, blocks.Count);
        Assert.All(blocks, body => Assert.Matches(@"font-display:\s*swap;", body));
        Assert.Equal(2, blocks.Count(b => b.Contains("\"Bricolage Grotesque\"", StringComparison.Ordinal)));
        Assert.Equal(4, blocks.Count(b => b.Contains("\"Atkinson Hyperlegible\"", StringComparison.Ordinal)));
        var zero = Assert.Single(blocks, b => b.Contains("\"Trip Planner Zero\"", StringComparison.Ordinal));
        Assert.Matches(@"unicode-range:\s*U\+0030;", zero);
    }

    [Fact]
    public void FontFaceUrls_AreSameOriginRelative_AndPointToExistingFiles()
    {
        var urls = FontFaceBlocks(BaseCss)
            .SelectMany(b => Regex.Matches(b, @"url\(\s*""?(?<url>[^"")]+)""?\s*\)").Select(m => m.Groups["url"].Value))
            .ToList();
        Assert.Equal(7, urls.Count);

        foreach (var url in urls)
        {
            Assert.DoesNotMatch(@"^(https?:)?//", url);
            Assert.StartsWith("../fonts/", url, StringComparison.Ordinal);
            Assert.True(File.Exists(Path.Combine(FontsDir, url["../fonts/".Length..])), $"Missing font file for {url}");
        }
    }

    [Fact]
    public void NoWebStylesheet_ReferencesARemoteFontService_OrDeclaresFacesOutsideBaseCss()
    {
        foreach (var file in WebStylesheets())
        {
            var css = File.ReadAllText(file);
            Assert.DoesNotContain("fonts.googleapis", css, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("fonts.gstatic", css, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("jsdelivr", css, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotMatch(@"@import\s+(url\()?\s*[""']?(https?:)?//", css);
            if (!string.Equals(Path.GetFileName(file), "base.css", StringComparison.Ordinal))
            {
                Assert.DoesNotContain("@font-face", css, StringComparison.Ordinal);
            }
        }
    }

    [Fact]
    public void HeadingRule_UsesTheDisplayFont_ForH1ToH3AndDisplayClasses_ButNotH4ToH6()
    {
        var rule = Regex.Match(BaseCss, @"(?<selectors>[^{}]+)\{\s*font-family:\s*var\(--tp-font-display\);\s*\}");
        Assert.True(rule.Success, "base.css has no rule that applies --tp-font-display.");

        var selectors = rule.Groups["selectors"].Value.Split(',').Select(s => s.Trim()).ToList();
        foreach (var expected in new[] { "h1", "h2", "h3", ".h1", ".h2", ".h3", ".tp-display", ".display-1", ".display-6" })
        {
            Assert.Contains(expected, selectors);
        }

        foreach (var excluded in new[] { "h4", "h5", "h6", ".h4", ".h5", ".h6" })
        {
            Assert.DoesNotContain(excluded, selectors);
        }

        Assert.DoesNotContain("font-weight", rule.Value, StringComparison.Ordinal);
    }

    [Fact]
    public void EveryFontFile_HasALicenseFile_AndAnAttributionRow()
    {
        var attribution = File.ReadAllText(Path.Combine(FontsDir, "ATTRIBUTION.md"));
        var fonts = Directory.EnumerateFiles(FontsDir, "*.woff2").Select(Path.GetFileName).OfType<string>().ToList();
        Assert.Equal(6, fonts.Count);

        foreach (var font in fonts)
        {
            Assert.Contains($"`{font}`", attribution, StringComparison.Ordinal);
            var license = font.StartsWith("bricolage-grotesque", StringComparison.Ordinal)
                ? "OFL-Bricolage-Grotesque.txt"
                : "OFL-Atkinson-Hyperlegible.txt";
            Assert.True(File.Exists(Path.Combine(FontsDir, license)), $"{font} has no license file {license}.");
        }
    }

    [Fact]
    public void FontPayload_StaysWithinTheBudgets()
    {
        var preloaded = new FileInfo(Path.Combine(FontsDir, PreloadedFile)).Length;
        Assert.True(preloaded <= PreloadBudgetBytes, $"Preloaded font is {preloaded} bytes; budget {PreloadBudgetBytes}.");

        var total = Directory.EnumerateFiles(FontsDir, "*.woff2").Sum(f => new FileInfo(f).Length);
        Assert.True(total <= TotalFontBudgetBytes, $"Fonts total {total} bytes; budget {TotalFontBudgetBytes}.");
    }

    [Fact]
    public void App_PreloadsExactlyOneFont_WithALiteralHrefEqualToTheStylesheetUrl()
    {
        var links = Regex.Matches(AppRazor, @"<link\b[^>]*\brel=""preload""[^>]*>").Select(m => m.Value).ToList();
        var fontLinks = links.Where(l => l.Contains("as=\"font\"", StringComparison.Ordinal)).ToList();
        Assert.Single(links);
        var link = Assert.Single(fontLinks);

        Assert.Contains("type=\"font/woff2\"", link, StringComparison.Ordinal);
        Assert.Contains("crossorigin", link, StringComparison.Ordinal);
        Assert.DoesNotContain("@Assets", link, StringComparison.Ordinal);

        var href = Regex.Match(link, @"href=""(?<href>[^""]+)""").Groups["href"].Value;
        Assert.Equal($"fonts/{PreloadedFile}", href);

        // base.css lives in css/, so ../fonts/<file> resolves to fonts/<file>.
        Assert.Contains($"url(\"../{href}\")", BaseCss, StringComparison.Ordinal);
    }

    [Fact]
    public void RadiusScale_UsesTheTrailheadValues_ForMediumAndLarge_AndKeepsSmallAndPill()
    {
        var tokens = WebAssets.TokensCss;
        Assert.Matches(@"--tp-radius-md:\s*\.5rem;", tokens);
        Assert.Matches(@"--tp-radius-lg:\s*\.75rem;", tokens);
        Assert.Matches(@"--tp-radius-sm:\s*\.375rem;", tokens);
        Assert.Matches(@"--tp-radius-pill:\s*999px;", tokens);
    }
}
