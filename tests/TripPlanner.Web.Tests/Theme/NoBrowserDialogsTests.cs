using System.Text.RegularExpressions;
using Xunit;

namespace TripPlanner.Web.Tests.Theme;

/// <summary>Constitution Principle X: confirmations use the shared in-app dialog, never the browser's native dialogs or hand-rolled modals.</summary>
public class NoBrowserDialogsTests
{
    private static readonly Regex NativeDialogCall = new(
        @"(?<![\w.])(window\.)?(confirm|alert|prompt)\s*\(|Invoke(Void)?Async(<[^>]+>)?\(\s*""(window\.)?(confirm|alert|prompt)""",
        RegexOptions.Compiled);

    private static readonly Regex HandRolledModal = new(@"modal\s+d-block|class=""modal[\s""]|modal-backdrop", RegexOptions.Compiled);

    private static IEnumerable<string> Sources(string pattern, params string[] roots) =>
        roots.SelectMany(root => Directory.EnumerateFiles(Path.Combine(WebAssets.WebRoot, root), pattern, SearchOption.AllDirectories));

    [Fact]
    public void Scripts_DoNotCallNativeBrowserDialogs()
    {
        var violations = new List<string>();
        foreach (var file in Sources("*.js", "wwwroot"))
        {
            if (file.Contains(Path.Combine("wwwroot", "lib"), StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            Collect(file, NativeDialogCall, violations);
        }

        Assert.True(violations.Count == 0, "Use ConfirmDialog instead of native dialogs:" + Environment.NewLine + string.Join(Environment.NewLine, violations));
    }

    [Fact]
    public void Components_DoNotInvokeNativeDialogsOrRenderHandRolledModals()
    {
        var violations = new List<string>();
        foreach (var file in Sources("*.razor", "Components").Concat(Sources("*.cs", "Components", "Features")))
        {
            Collect(file, NativeDialogCall, violations);
            Collect(file, HandRolledModal, violations);
        }

        Assert.True(violations.Count == 0, "Use ConfirmDialog/AppDialog instead:" + Environment.NewLine + string.Join(Environment.NewLine, violations));
    }

    private static void Collect(string file, Regex pattern, List<string> violations)
    {
        var text = File.ReadAllText(file);
        foreach (Match m in pattern.Matches(text))
        {
            var line = text.AsSpan(0, m.Index).Count('\n') + 1;
            violations.Add($"{Path.GetRelativePath(WebAssets.RepoRoot, file)}:{line}: {m.Value}");
        }
    }
}
