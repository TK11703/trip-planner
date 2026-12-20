using System.Text.RegularExpressions;
using TripPlanner.Web.Tests.Theme;

namespace TripPlanner.Web.Tests.Navigation;

/// <summary>
/// FR-009: the family a path belongs to is decided in one place (<c>RouteFamilies</c>). This scans the Web project
/// for a second copy of that logic: a prefix test against a family's path, or a comparison of a current-path
/// variable with one. Returnurl allow-lists and link targets are not route-family logic and do not match.
/// </summary>
public sealed class NoSecondRouteFamilyTests
{
    private const string Families = "(?:trips|favorites|inbox|notifications|profile|faq|about|currency-converter)";

    private static readonly Regex[] Patterns =
    [
        new(@"StartsWith\(\s*""/" + Families + @"/?""", RegexOptions.Compiled),
        new(@"\b(?:\w*[Cc]urrent\w*|\w*[Ll]ocation\w*|path)\b\s*(?:==|!=)\s*""/" + Families + @"/?""", RegexOptions.Compiled),
        new(@"\b(?:\w*[Cc]urrent\w*|\w*[Ll]ocation\w*|path)\b\s*\.Equals\(\s*""/" + Families + @"/?""", RegexOptions.Compiled),
        new(@"\b(?:\w*[Cc]urrent\w*|\w*[Ll]ocation\w*|path)\b\s+is\s+""/" + Families + @"/?""", RegexOptions.Compiled)
    ];

    private static readonly string[] Allowed = ["RouteFamily.cs", "NavigationCatalog.cs"];

    internal static IReadOnlyList<int> FindViolations(string content)
    {
        var lines = content.Split('\n');
        return Enumerable.Range(0, lines.Length)
            .Where(index => Patterns.Any(pattern => pattern.IsMatch(lines[index])))
            .Select(index => index + 1)
            .ToList();
    }

    [Fact]
    public void OnlyTheSharedMatcherDecidesRouteFamilies()
    {
        var root = WebAssets.WebRoot;
        var files = Directory.EnumerateFiles(Path.Combine(root, "Components"), "*.razor", SearchOption.AllDirectories)
            .Concat(Directory.EnumerateFiles(Path.Combine(root, "Features"), "*.cs", SearchOption.AllDirectories))
            .Where(file => !Allowed.Contains(Path.GetFileName(file)));

        var violations = files
            .SelectMany(file => FindViolations(File.ReadAllText(file)).Select(line => $"{Path.GetRelativePath(root, file)}:{line}"))
            .ToList();

        Assert.True(violations.Count == 0, "Route-family logic outside RouteFamily.cs: " + string.Join(", ", violations));
    }

    [Theory]
    [InlineData("var active = path.StartsWith(\"/trips/\", StringComparison.OrdinalIgnoreCase);")]
    [InlineData("return _currentPath == \"/trips\";")]
    [InlineData("var on = CurrentPath.Equals(\"/favorites\", StringComparison.OrdinalIgnoreCase);")]
    [InlineData("if (path == \"/inbox\") { }")]
    [InlineData("var isHome = location is \"/profile\";")]
    public void TheScanFlagsAViolatingLine(string sample)
        => Assert.Equal([1], FindViolations(sample));

    [Theory]
    [InlineData("else if (canonicalPath == \"/favorites\")")]
    [InlineData("href=\"/trips\"")]
    [InlineData("Navigation.NavigateTo(\"/trips/new\");")]
    public void TheScanIgnoresReturnUrlAllowListsAndLinkTargets(string sample)
        => Assert.Empty(FindViolations(sample));
}
