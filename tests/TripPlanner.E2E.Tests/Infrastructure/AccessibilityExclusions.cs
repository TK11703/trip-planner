namespace TripPlanner.E2E.Tests.Infrastructure;

/// <summary>A reviewed exception to the accessibility scan. Every entry needs a reason; keep this list short.</summary>
public sealed record AccessibilityExclusion(string RuleId, string TargetContains, string Reason);

public static class AccessibilityExclusions
{
    public static readonly IReadOnlyList<AccessibilityExclusion> All =
    [
        new("color-contrast", ".leaflet-", "Leaflet owns the map tile, attribution, and control DOM; tile imagery has no stable background to measure."),
        new("aria-hidden-focus", ".leaflet-", "Leaflet marks panes aria-hidden while keeping focusable controls inside them."),
        new("scrollable-region-focusable", ".leaflet-", "Leaflet popups scroll internally without a keyboard stop of their own.")
    ];

    public static bool IsExcluded(string ruleId, string target)
        => All.Any(e => e.RuleId == ruleId && target.Contains(e.TargetContains, StringComparison.Ordinal));
}
