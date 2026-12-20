using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;
using Microsoft.Playwright;

namespace TripPlanner.E2E.Tests.Infrastructure;

/// <summary>Runs axe-core over a page in a given theme and viewport and reports serious or critical violations.</summary>
public static class AccessibilityScanner
{
    public static readonly ViewportScenario Wide = new("wide", 1280, 900);
    public static readonly ViewportScenario Narrow = new("narrow", 360, 800);

    private static readonly string[] Tags = ["wcag2a", "wcag2aa", "wcag21a", "wcag21aa", "wcag22aa"];

    public static async Task<IReadOnlyList<string>> ScanScreenAsync(
        BrowserFixture browsers, KeyScreen screen, string theme, ViewportScenario viewport, bool signedIn = false)
    {
        var (context, page) = signedIn
            ? await browsers.NewSignedInPageAsync(viewport)
            : await browsers.NewPageAsync(viewport);
        await using var _ = context;

        await context.AddCookiesAsync([new Cookie { Name = "tp-theme", Value = theme, Url = E2EEnvironment.BaseUrl! }]);
        await page.EmulateMediaAsync(new PageEmulateMediaOptions { ColorScheme = theme == "dark" ? ColorScheme.Dark : ColorScheme.Light });
        await page.GotoAsync(E2EEnvironment.Url(screen.Path));
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        return await ScanPageAsync(page, $"{screen.Name} [{theme}, {viewport.Name} {viewport.Width}px]");
    }

    /// <summary>Scans the current page; retries once because late hydration can change the DOM mid-scan.</summary>
    public static async Task<IReadOnlyList<string>> ScanPageAsync(IPage page, string label)
    {
        var violations = await RunOnceAsync(page, label);
        if (violations.Count == 0)
        {
            return violations;
        }

        await page.WaitForTimeoutAsync(500);
        return await RunOnceAsync(page, label);
    }

    private static async Task<IReadOnlyList<string>> RunOnceAsync(IPage page, string label)
    {
        await page.WaitForTimeoutAsync(400); // let the shell's short color transitions finish so contrast is measured at rest

        var results = await page.RunAxe(new AxeRunOptions
        {
            RunOnly = new RunOnlyOptions { Type = "tag", Values = [.. Tags] }
        });

        var report = new List<string>();
        foreach (var violation in results.Violations.Where(v => v.Impact is "serious" or "critical"))
        {
            foreach (var node in violation.Nodes)
            {
                var target = node.Target.ToString() ?? string.Empty;
                if (AccessibilityExclusions.IsExcluded(violation.Id, target))
                {
                    continue;
                }

                report.Add($"{label}: {violation.Id} ({violation.Impact}) at {target}: {violation.Help}");
            }
        }

        return report;
    }
}
