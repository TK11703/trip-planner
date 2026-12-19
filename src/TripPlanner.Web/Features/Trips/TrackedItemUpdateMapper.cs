using TripPlanner.Contracts.Common;
using TripPlanner.Contracts.TripItems;
using TripPlanner.Contracts.Trips;

namespace TripPlanner.Web.Features.Trips;

/// <summary>Pure helpers for assigning an unassigned item to a leg with the existing update call.</summary>
public static class TrackedItemUpdateMapper
{
    /// <summary>Copies every field of the item into an update request and changes only the leg.</summary>
    public static UpdateTrackedItemRequest ToUpdateRequest(TrackedItemDto item, Guid? tripLegId)
        => new(tripLegId, item.ItemType, item.Title, item.Location, item.StartLocal, item.StartTimeZoneId,
            item.EndLocal, item.EndTimeZoneId, item.DisplayColor, item.ConfirmationCode, item.Notes, item.EstimatedCost);

    /// <summary>Legs that can hold items and whose window covers the item's start, ordered by start. The API stays the authority.</summary>
    public static IReadOnlyList<TripLegDto> EligibleLegs(TrackedItemDto item, IEnumerable<TripLegDto> legs)
        => legs.Where(leg => leg.CanContainItems
                && Instant(leg.StartLocal, leg.StartTimeZoneId) <= item.StartsAt
                && item.StartsAt <= Instant(leg.EndLocal, leg.EndTimeZoneId))
            .OrderBy(leg => leg.StartLocal)
            .ThenBy(leg => leg.SortOrder)
            .ToList();

    private static DateTimeOffset Instant(DateTime local, string timeZoneId)
    {
        var unspecified = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
        var zone = TimezoneOptions.FindTimeZone(timeZoneId);
        if (zone is null) return new DateTimeOffset(unspecified, TimeSpan.Zero);

        return new DateTimeOffset(unspecified, zone.IsInvalidTime(unspecified)
            ? zone.GetUtcOffset(unspecified.AddHours(1))
            : zone.GetUtcOffset(unspecified));
    }
}
