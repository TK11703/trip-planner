using System.Text.RegularExpressions;
using Xunit;

namespace TripPlanner.Web.Tests.Theme;

/// <summary>Constitution Principle IX: icons come from the application icon set; emoji are never interface icons.</summary>
public class NoEmojiInUiTests
{
    // Pictographs, dingbats, misc technical (hourglass), the refresh arrow used as an icon, and the emoji variation selector.
    private static readonly Regex Pictograph = new(
        @"[\u21BA-\u21BB\u231A-\u231B\u2300-\u23FF\u2600-\u27BF\u2B00-\u2BFF\uFE0F]|[\uD83C-\uD83E][\uDC00-\uDFFF]",
        RegexOptions.Compiled);

    private static IEnumerable<string> RazorFiles() =>
        Directory.EnumerateFiles(Path.Combine(WebAssets.WebRoot, "Components"), "*.razor", SearchOption.AllDirectories);

    [Fact]
    public void RazorFiles_ContainNoEmojiOrPictographs()
    {
        var violations = new List<string>();
        foreach (var file in RazorFiles())
        {
            var text = File.ReadAllText(file);
            foreach (Match m in Pictograph.Matches(text))
            {
                var line = text.AsSpan(0, m.Index).Count('\n') + 1;
                violations.Add($"{Path.GetRelativePath(WebAssets.RepoRoot, file)}:{line}");
            }
        }

        Assert.True(violations.Count == 0, "Use ActionIcon instead of emoji:" + Environment.NewLine + string.Join(Environment.NewLine, violations));
    }
}
