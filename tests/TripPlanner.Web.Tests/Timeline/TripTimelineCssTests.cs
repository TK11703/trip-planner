using System.Text.RegularExpressions;
using Xunit;

namespace TripPlanner.Web.Tests.Timeline;

public class TripTimelineCssTests
{
    private static readonly string Css = File.ReadAllText(LocateAppCss())
        + File.ReadAllText(Path.Combine(Path.GetDirectoryName(LocateAppCss())!, "trip-surfaces.css"));

    private static string LocateAppCss()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "src", "TripPlanner.Web", "wwwroot", "css", "app.css");
            if (File.Exists(candidate))
            {
                return candidate;
            }
            dir = dir.Parent;
        }

        throw new FileNotFoundException("Could not locate src/TripPlanner.Web/wwwroot/css/app.css from the test output directory.");
    }

    private static string Block(string selector)
    {
        var match = Regex.Match(Css, Regex.Escape(selector) + @"\s*\{(?<body>[^}]*)\}");
        Assert.True(match.Success, $"Expected a CSS rule for '{selector}'.");
        return match.Groups["body"].Value;
    }

    [Fact]
    public void ItemBar_IsNotFullRowHeight()
    {
        var body = Block(".ttl-item");
        // Item bars use a fixed per-lane height so overlapping items can stack
        // vertically instead of covering the whole row.
        Assert.Contains("height: var(--ttl-item-h", body);
        Assert.DoesNotContain("height: calc(var(--ttl-row-h) - .8rem)", body);
        Assert.DoesNotContain("height: calc(var(--ttl-row-h) * .5)", body);
    }

    [Fact]
    public void LegBand_IsNonInteractive()
    {
        var body = Block(".ttl-leg-band");
        Assert.Contains("pointer-events: none", body);
    }

    [Fact]
    public void LegBand_UsesThemeableTokens()
    {
        var body = Block(".ttl-leg-band");
        Assert.Contains("--tp-timeline-band", body);
        Assert.Contains("--tp-timeline-band-border", body);
    }

    [Fact]
    public void Tokens_DefineTimelineBandTokensForBothThemes()
    {
        var tokens = File.ReadAllText(Path.Combine(Path.GetDirectoryName(LocateAppCss())!, "tokens.css"));
        // Each role is one light-dark(day, night) declaration, so a single declaration covers both themes.
        Assert.Matches(@"--tp-timeline-band:\s*light-dark\(", tokens);
        Assert.Matches(@"--tp-timeline-band-border:\s*light-dark\(", tokens);
        Assert.Matches(@"--tp-timeline-band-inner:\s*light-dark\(", tokens);
    }
}
