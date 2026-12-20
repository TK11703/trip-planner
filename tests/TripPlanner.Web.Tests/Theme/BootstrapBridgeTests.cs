using System.Text.RegularExpressions;
using Xunit;

namespace TripPlanner.Web.Tests.Theme;

/// <summary>Bootstrap is themed only by mapping documented variables from tokens, in one file.</summary>
public class BootstrapBridgeTests
{
    private static readonly string Bridge = WebAssets.Css("bootstrap-bridge.css");

    [Theory]
    [InlineData("--bs-body-bg", "--tp-page")]
    [InlineData("--bs-body-color", "--tp-text")]
    [InlineData("--bs-body-font-family", "--tp-font-sans")]
    [InlineData("--bs-border-color", "--tp-border")]
    [InlineData("--bs-link-color", "--tp-link")]
    [InlineData("--bs-link-color-rgb", "--tp-link-rgb")]
    [InlineData("--bs-primary", "--tp-primary")]
    [InlineData("--bs-primary-rgb", "--tp-primary-rgb")]
    [InlineData("--bs-success", "--tp-success")]
    [InlineData("--bs-danger", "--tp-danger")]
    [InlineData("--bs-warning", "--tp-warning")]
    [InlineData("--bs-warning-rgb", "--tp-warning-rgb")]
    [InlineData("--bs-info", "--tp-info")]
    [InlineData("--bs-primary-bg-subtle", "--tp-primary-soft")]
    [InlineData("--bs-success-bg-subtle", "--tp-success-soft")]
    [InlineData("--bs-warning-bg-subtle", "--tp-warning-soft")]
    [InlineData("--bs-danger-bg-subtle", "--tp-danger-soft")]
    [InlineData("--bs-info-bg-subtle", "--tp-info-soft")]
    [InlineData("--bs-btn-bg", "--tp-primary")]
    [InlineData("--bs-card-bg", "--tp-surface-raised")]
    [InlineData("--bs-modal-bg", "--tp-surface-overlay")]
    [InlineData("--bs-dropdown-bg", "--tp-surface-overlay")]
    [InlineData("--bs-list-group-bg", "--tp-surface-raised")]
    [InlineData("--bs-accordion-bg", "--tp-surface-raised")]
    public void BridgeMapsBootstrapVariableFromToken(string bootstrapVariable, string token)
    {
        Assert.Matches(Regex.Escape(bootstrapVariable) + @":\s*[^;]*var\(" + Regex.Escape(token) + @"\)", Bridge);
    }

    [Fact]
    public void BridgeContainsNoRawColors()
    {
        Assert.DoesNotMatch(@"#[0-9a-fA-F]{3,8}\b|rgba?\(", Bridge);
    }

    [Fact]
    public void HeroHeadings_UseTheThemeTextColor()
    {
        // The photo hero is gone (048): no bridge rule recolors headings for it, and the visitor hero never uses the on-image tokens.
        Assert.DoesNotContain(".hero-welcome", Bridge);
        Assert.DoesNotContain("--tp-on-image", Bridge);
        Assert.DoesNotContain("--tp-on-image", WebAssets.Css("dashboard.css"));
    }

    [Theory]
    [InlineData("light")]
    [InlineData("dark")]
    public void RgbCompanionTriplets_EqualTheirHexRoles(string theme)
    {
        var tokens = WebAssets.LightDarkHexTokens();
        var companions = WebAssets.RgbCompanions(theme);
        var night = theme == "dark";

        string Hex(string role) => night ? tokens[role].Night : tokens[role].Day;
        var expected = new Dictionary<string, string>
        {
            ["tp-primary-rgb"] = Hex("tp-primary"),
            ["tp-primary-hover-rgb"] = Hex("tp-primary-hover"),
            ["tp-link-rgb"] = Hex("tp-link"),
            ["tp-secondary-rgb"] = Hex("tp-secondary"),
            ["tp-success-rgb"] = Hex("tp-success"),
            ["tp-warning-rgb"] = Hex("tp-warning"),
            ["tp-accent-rgb"] = Hex("tp-accent"),
            ["tp-danger-rgb"] = Hex("tp-danger"),
            ["tp-info-rgb"] = Hex("tp-info"),
            ["tp-text-rgb"] = Hex("tp-text"),
            ["tp-page-rgb"] = Hex("tp-page")
        };

        foreach (var (name, hex) in expected)
        {
            Assert.True(companions.TryGetValue(name, out var triplet), $"--{name} missing for {theme}.");
            Assert.Equal(WebAssets.HexToRgbTriplet(hex), triplet);
        }
    }

    [Fact]
    public void VendoredBootstrap_IsNotModified()
    {
        var css = File.ReadAllText(Path.Combine(WebAssets.WebRoot, "wwwroot", "lib", "bootstrap", "dist", "css", "bootstrap.css"));
        Assert.DoesNotContain("--tp-", css);
    }
}
