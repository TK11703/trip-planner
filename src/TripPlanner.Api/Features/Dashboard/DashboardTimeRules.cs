using TripPlanner.Contracts.Common;
using TripPlanner.Database.Dashboard;

namespace TripPlanner.Api.Features.Dashboard;

/// <summary>Where a trip stands relative to "today" in its own reference zone.</summary>
public enum DashboardTripStanding
{
    Past,
    Upcoming,
    InProgress
}

/// <summary>The zone, calendar day, and day numbers of one trip at one instant.</summary>
public readonly record struct DashboardTripTiming(
    string ZoneId,
    DateOnly Today,
    DashboardTripStanding Standing,
    int TotalDays,
    int? DayNumber,
    int? DaysUntilStart);

/// <summary>Pure rules for the reference zone, "today", phase and day numbers. No I/O and no clock of its own:
/// the caller passes <c>nowUtc</c>. Day numbers use <see cref="DateOnly.DayNumber"/> arithmetic only, so a
/// 23- or 25-hour day can never skip or repeat a day.</summary>
public static class DashboardTimeRules
{
    public const string FallbackZoneId = "UTC";

    /// <summary>First candidate that is non-blank and resolves through <see cref="TimezoneOptions"/>, in order:
    /// stay start, travel end, item start, profile, then UTC. An unresolvable value is skipped, never an error.</summary>
    public static (string Id, TimeZoneInfo Zone) ResolveReferenceZone(
        string? stayStartZoneId,
        string? travelEndZoneId,
        string? itemStartZoneId,
        string? profileZoneId)
    {
        foreach (var candidate in new[] { stayStartZoneId, travelEndZoneId, itemStartZoneId, profileZoneId })
        {
            var id = candidate?.Trim();
            if (string.IsNullOrEmpty(id)) continue;

            var zone = TimezoneOptions.FindTimeZone(id);
            if (zone is not null) return (id, zone);
        }

        return (FallbackZoneId, TimezoneOptions.FindTimeZone(FallbackZoneId) ?? TimeZoneInfo.Utc);
    }

    public static DateOnly Today(DateTimeOffset nowUtc, TimeZoneInfo zone)
        => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(nowUtc, zone).DateTime);

    public static DashboardTripStanding Phase(DateOnly startDate, DateOnly endDate, DateOnly today)
    {
        if (endDate < today) return DashboardTripStanding.Past;
        if (startDate > today) return DashboardTripStanding.Upcoming;
        return DashboardTripStanding.InProgress;
    }

    public static int TotalDays(DateOnly startDate, DateOnly endDate) => endDate.DayNumber - startDate.DayNumber + 1;

    /// <summary>1-based day of the trip; meaningful only while in progress.</summary>
    public static int DayNumber(DateOnly startDate, DateOnly today) => today.DayNumber - startDate.DayNumber + 1;

    /// <summary>Whole calendar days until the start; meaningful only while upcoming.</summary>
    public static int DaysUntilStart(DateOnly startDate, DateOnly today) => startDate.DayNumber - today.DayNumber;

    public static DashboardTripTiming Evaluate(DashboardTripFact trip, string? profileZoneId, DateTimeOffset nowUtc)
    {
        var (zoneId, zone) = ResolveReferenceZone(trip.StayStartZoneId, trip.TravelEndZoneId, trip.ItemStartZoneId, profileZoneId);
        var today = Today(nowUtc, zone);
        var standing = Phase(trip.StartDate, trip.EndDate, today);
        return new DashboardTripTiming(
            zoneId,
            today,
            standing,
            TotalDays(trip.StartDate, trip.EndDate),
            standing == DashboardTripStanding.InProgress ? DayNumber(trip.StartDate, today) : null,
            standing == DashboardTripStanding.Upcoming ? DaysUntilStart(trip.StartDate, today) : null);
    }
}
