using System.Text.RegularExpressions;
using Xunit;

namespace TripPlanner.Web.Tests.Theme;

/// <summary>The palette contract and tokens.css are two views of one decision; they must agree.</summary>
public class PaletteDocumentSyncTests
{
    private static readonly string DocPath = Path.Combine(
        WebAssets.RepoRoot, "specs", "035-design-tokens-theme-engine", "contracts", "color-palettes.md");

    [Fact]
    public void EveryDocumentedRoleMatchesTokensCss()
    {
        Assert.True(File.Exists(DocPath), $"Missing palette contract at {DocPath}");
        var tokens = WebAssets.LightDarkHexTokens();
        var rows = Regex.Matches(
            File.ReadAllText(DocPath),
            @"^\|[^|\r\n]+\|\s*`--(?<name>tp-[a-z0-9-]+)`\s*\|\s*`(?<day>#[0-9A-Fa-f]{6})`\s*\|\s*`(?<night>#[0-9A-Fa-f]{6})`\s*\|",
            RegexOptions.Multiline);

        Assert.True(rows.Count >= 30, $"Expected at least 30 documented role rows, found {rows.Count}.");
        foreach (Match row in rows)
        {
            var name = row.Groups["name"].Value;
            Assert.True(tokens.TryGetValue(name, out var actual), $"--{name} is documented but not declared in tokens.css.");
            Assert.Equal(row.Groups["day"].Value.ToUpperInvariant(), actual.Day);
            Assert.Equal(row.Groups["night"].Value.ToUpperInvariant(), actual.Night);
        }
    }

    [Fact]
    public void EveryDocumentedItemSwatchMatchesTokensCss()
    {
        var plain = WebAssets.PlainHexTokens();
        var rows = Regex.Matches(
            File.ReadAllText(DocPath),
            @"^\|\s*(?<name>[a-z]+)\s*\|\s*`(?<swatch>#[0-9A-Fa-f]{6})`\s*\|\s*`#[0-9A-Fa-f]{6}`\s*\|",
            RegexOptions.Multiline);

        Assert.Equal(16, rows.Count);
        foreach (Match row in rows)
        {
            Assert.Equal(row.Groups["swatch"].Value.ToUpperInvariant(), plain[$"tp-item-{row.Groups["name"].Value}"]);
        }
    }
}
