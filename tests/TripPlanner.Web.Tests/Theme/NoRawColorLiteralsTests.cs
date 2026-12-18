using System.Text.RegularExpressions;
using Xunit;

namespace TripPlanner.Web.Tests.Theme;

/// <summary>Constitution Principle VI: tokens.css is the only place a raw color may be written.</summary>
public class NoRawColorLiteralsTests
{
    private static readonly Regex Hex = new(@"(?<![&\w-])#[0-9a-fA-F]{8}\b|(?<![&\w-])#[0-9a-fA-F]{6}\b|(?<![&\w-])#[0-9a-fA-F]{3}\b", RegexOptions.Compiled);
    private static readonly Regex Functional = new(@"\b(?:rgb|rgba|hsl|hsla|hwb|lab|lch|oklab|oklch)\(", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private const string Names = "white|black|red|blue|green|gray|grey|yellow|orange|purple|pink|silver|maroon|lime|aqua|fuchsia|olive|navy|teal|lightyellow|lightgray|lightgrey|darkgray|darkgrey|gold|brown|crimson";
    private static readonly Regex NamedInCss = new(
        @"(?:(?:^|[;{\s])(?:color|background|background-color|border|border-[a-z]+|outline|outline-color|fill|stroke|box-shadow|text-shadow|caret-color|accent-color)\s*:[^;{}]*?(?<![\w#-])(?:" + Names + @")(?![\w(-]))",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static string Root => WebAssets.WebRoot;

    private static IEnumerable<string> StyleFiles() =>
        Directory.EnumerateFiles(Path.Combine(Root, "wwwroot", "css"), "*.css")
            .Where(f => !string.Equals(Path.GetFileName(f), "tokens.css", StringComparison.OrdinalIgnoreCase))
            .Concat(Directory.EnumerateFiles(Path.Combine(Root, "Components"), "*.css", SearchOption.AllDirectories));

    private static IEnumerable<string> RazorFiles() =>
        Directory.EnumerateFiles(Path.Combine(Root, "Components"), "*.razor", SearchOption.AllDirectories);

    private static IEnumerable<string> ScriptFiles() =>
        Directory.EnumerateFiles(Path.Combine(Root, "wwwroot", "js"), "*.js", SearchOption.AllDirectories);

    private static string StripCssComments(string text) => Regex.Replace(text, @"/\*.*?\*/", m => new string(' ', m.Length), RegexOptions.Singleline);

    private static string StripJsComments(string text) =>
        Regex.Replace(Regex.Replace(text, @"/\*.*?\*/", m => new string(' ', m.Length), RegexOptions.Singleline), @"(?<![:'""])//[^\r\n]*", string.Empty);

    private static IEnumerable<string> Violations(IEnumerable<string> files, Func<string, string> clean, bool includeNamed)
    {
        foreach (var file in files)
        {
            var text = clean(File.ReadAllText(file));
            var relative = Path.GetRelativePath(WebAssets.RepoRoot, file);
            foreach (var regex in includeNamed ? new[] { Hex, Functional, NamedInCss } : new[] { Hex, Functional })
            {
                foreach (Match m in regex.Matches(text))
                {
                    var line = text.AsSpan(0, m.Index).Count('\n') + 1;
                    yield return $"{relative}:{line}: {m.Value.Trim()}";
                }
            }
        }
    }

    [Fact]
    public void Stylesheets_ContainNoRawColors_OutsideTokensCss()
    {
        var violations = Violations(StyleFiles(), StripCssComments, includeNamed: true).ToList();
        Assert.True(violations.Count == 0, "Raw colors belong in tokens.css:" + Environment.NewLine + string.Join(Environment.NewLine, violations));
    }

    [Fact]
    public void RazorFiles_ContainNoRawColors()
    {
        var violations = Violations(RazorFiles(), t => t, includeNamed: false).ToList();
        Assert.True(violations.Count == 0, "Use design tokens instead of raw colors:" + Environment.NewLine + string.Join(Environment.NewLine, violations));
    }

    [Fact]
    public void Scripts_ContainNoRawColors()
    {
        var violations = Violations(ScriptFiles(), StripJsComments, includeNamed: false).ToList();
        Assert.True(violations.Count == 0, "Read colors from tokens instead:" + Environment.NewLine + string.Join(Environment.NewLine, violations));
    }

    [Fact]
    public void Scanner_FlagsAKnownBadSample()
    {
        Assert.Matches(Hex, "color: #123456;");
        Assert.Matches(Functional, "background: rgba(0, 0, 0, .5)");
        Assert.Matches(NamedInCss, "  background: white;");
        Assert.DoesNotMatch(Hex, "&#10003; id=\"#abcdefg\"");
        Assert.DoesNotMatch(NamedInCss, "white-space: nowrap;");
    }
}
