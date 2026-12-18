using TripPlanner.Contracts.TripItems;

namespace TripPlanner.Web.Features.Theme;

/// <summary>Maps a stored item color name to its design token; unknown names fall back to the default color.</summary>
public static class ItemColorTokens
{
    public static string Swatch(string? color) => $"var(--tp-item-{TrackedItemColors.Normalize(color)})";

    /// <summary>Class that supplies the swatch and tinted-chip custom properties for a timeline item.</summary>
    public static string ChipClass(string? color) => $"tp-item-{TrackedItemColors.Normalize(color)}";
}
