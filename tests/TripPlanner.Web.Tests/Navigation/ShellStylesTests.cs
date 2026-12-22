using System.Text.RegularExpressions;
using Xunit;

namespace TripPlanner.Web.Tests.Navigation;

/// <summary>The shell is styled only from the 035 tokens and keeps the 036 presentation decisions.</summary>
public class ShellStylesTests
{
    private static string Read(params string[] relative) =>
        File.ReadAllText(Path.Combine([Theme.WebAssets.WebRoot, .. relative]));

    private static readonly string NavMenu = Read("Components", "Layout", "NavMenu.razor.css");
    private static readonly string MainLayout = Read("Components", "Layout", "MainLayout.razor.css");
    private static readonly string Heading = Read("Components", "Shared", "EntryPageHeading.razor.css");
    private static readonly string App = Read("wwwroot", "css", "app.css");

    [Fact]
    public void Sidebar_UsesSurfaceMatchedNavTokens()
    {
        Assert.Contains("background: var(--tp-nav-bg);", NavMenu);
        Assert.Contains("background: var(--tp-nav-active-bg);", NavMenu);
        Assert.Contains("inset 3px 0 var(--tp-nav-active-edge)", NavMenu);
        Assert.Contains("background: var(--tp-scrim);", NavMenu);
    }

    [Fact]
    public void Sidebar_HasNoSearchRulesAndUsesMotionAndLayerTokens()
    {
        Assert.DoesNotContain("topbar-search", NavMenu);
        Assert.Contains("var(--tp-duration-fast)", NavMenu);
        Assert.Contains("z-index: var(--tp-z-drawer);", NavMenu);
    }

    [Fact]
    public void SkipLink_IsHiddenUntilFocusedAndUsesPrimaryTokens()
    {
        var rule = Regex.Match(MainLayout, @"\.skip-link\s*\{(?<body>[^}]*)\}").Groups["body"].Value;
        Assert.Contains("translateY(-300%)", rule);
        Assert.Contains("background: var(--tp-primary);", rule);
        Assert.Contains("color: var(--tp-on-primary);", rule);
        Assert.Matches(@"\.skip-link:focus-visible\s*\{\s*transform: none;", MainLayout);
    }

    [Fact]
    public void PageHeading_IsReadableSentenceCaseAndGrowsWithItsContent()
    {
        Assert.DoesNotContain("min-height: var(--app-header-height", Heading); // the heading is page content now, not a fixed band
        Assert.Contains("font-size: var(--tp-text-2xl);", Heading);
        Assert.DoesNotMatch(@"(?<!min-)height:\s*40px", Heading);
        Assert.DoesNotMatch(@"h1\s*\{[^}]*text-transform:\s*uppercase", Heading);
    }

    [Fact]
    public void PageBackground_IsFlat()
    {
        Assert.DoesNotContain("radial-gradient", App);
        Assert.Matches(@"body\s*\{[^}]*background-color:\s*var\(--tp-page\)", Theme.WebAssets.Css("base.css"));
    }
}
