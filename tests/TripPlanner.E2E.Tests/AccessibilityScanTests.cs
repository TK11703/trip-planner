using Microsoft.Playwright;
using TripPlanner.E2E.Tests.Infrastructure;
using Xunit;

namespace TripPlanner.E2E.Tests;

/// <summary>Serious and critical axe violations fail the build for every key screen, theme, and viewport.</summary>
[Trait("Category", "E2E")]
[Collection(BrowserFixture.CollectionName)]
public sealed class AccessibilityScanTests(BrowserFixture browsers)
{
    public static TheoryData<string, string, string, bool> Matrix()
    {
        var data = new TheoryData<string, string, string, bool>();
        foreach (var screen in KeyScreens.Public)
        {
            foreach (var theme in new[] { "light", "dark" })
            {
                data.Add(screen.Name, screen.Path, theme, true);
                data.Add(screen.Name, screen.Path, theme, false);
            }
        }

        return data;
    }

    [AppUnderTestTheory]
    [MemberData(nameof(Matrix))]
    public async Task KeyScreen_HasNoSeriousOrCriticalViolations(string name, string path, string theme, bool wide)
    {
        var viewport = wide ? AccessibilityScanner.Wide : AccessibilityScanner.Narrow;

        var violations = await AccessibilityScanner.ScanScreenAsync(browsers, new KeyScreen(name, path, false), theme, viewport);

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    public static TheoryData<string, string, string, bool> SignedInMatrix()
    {
        var data = new TheoryData<string, string, string, bool>();
        foreach (var screen in KeyScreens.SignedIn)
        {
            foreach (var theme in new[] { "light", "dark" })
            {
                data.Add(screen.Name, screen.Path, theme, true);
                data.Add(screen.Name, screen.Path, theme, false);
            }
        }

        return data;
    }

    /// <summary>Feature 047: the bottom bar is a signed-in surface, so the scan covers the signed-in screens at 360px and 1280px.</summary>
    [SignedInAppUnderTestTheory]
    [MemberData(nameof(SignedInMatrix))]
    public async Task SignedInKeyScreen_HasNoSeriousOrCriticalViolations(string name, string path, string theme, bool wide)
    {
        var viewport = wide ? AccessibilityScanner.Wide : AccessibilityScanner.Narrow;

        var violations = await AccessibilityScanner.ScanScreenAsync(browsers, new KeyScreen(name, path, true), theme, viewport, signedIn: true);

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    [AppUnderTestFact]
    public async Task Scanner_ReportsAnUnnamedButton_SoTheGateIsProvenToFail()
    {
        var (context, page) = await browsers.NewPageAsync(AccessibilityScanner.Wide);
        await using var _ = context;
        await page.GotoAsync(E2EEnvironment.Url("/about"));
        await page.EvaluateAsync("() => document.querySelector('main, .app-content').insertAdjacentHTML('beforeend', '<button type=\"button\" id=\"axe-negative-control\"></button>')");

        var violations = await AccessibilityScanner.ScanPageAsync(page, "negative control");

        Assert.Contains(violations, v => v.Contains("button-name", StringComparison.Ordinal) && v.Contains("axe-negative-control", StringComparison.Ordinal));
    }
}
