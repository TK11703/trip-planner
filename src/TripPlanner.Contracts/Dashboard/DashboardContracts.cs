using System.Text.Json;
using System.Text.Json.Serialization;
using TripPlanner.Contracts.Trips;

namespace TripPlanner.Contracts.Dashboard;

/// <summary>Everything the signed-in Home page needs, in one bounded response. Every id, name, title and
/// count belongs to a trip the caller owns or that is shared with the caller, or is the caller's own draft count.</summary>
public sealed record DashboardSummaryResponse(
    DateTimeOffset GeneratedAtUtc,
    DashboardNowTrip? NowTrip,
    DashboardAttention Attention,
    IReadOnlyList<TripSummary> OtherTrips,
    int TotalTripCount);

[JsonConverter(typeof(DashboardTripPhaseJsonConverter))]
public enum DashboardTripPhase
{
    InProgress,
    Upcoming
}

public sealed class DashboardTripPhaseJsonConverter : JsonStringEnumConverter<DashboardTripPhase>
{
    public DashboardTripPhaseJsonConverter() : base(JsonNamingPolicy.CamelCase) { }
}

[JsonConverter(typeof(DashboardNextUpKindJsonConverter))]
public enum DashboardNextUpKind
{
    TrackedItem,
    TravelLeg
}

public sealed class DashboardNextUpKindJsonConverter : JsonStringEnumConverter<DashboardNextUpKind>
{
    public DashboardNextUpKindJsonConverter() : base(JsonNamingPolicy.CamelCase) { }
}

/// <summary>The trip for the Now card. DayNumber is set only in progress and DaysUntilStart only when upcoming.</summary>
public sealed record DashboardNowTrip(
    Guid TripId,
    string Name,
    DateOnly StartDate,
    DateOnly EndDate,
    string ReferenceTimeZoneId,
    DashboardTripPhase Phase,
    int? DayNumber,
    int TotalDays,
    int? DaysUntilStart,
    TripAccessLevel AccessLevel,
    bool IsOwner,
    bool CanAddItems,
    int PlannedItemCount,
    IReadOnlyList<DashboardNextUpItem> NextUp);

/// <summary>An unfinished tracked item or travel leg, never a stay leg.</summary>
public sealed record DashboardNextUpItem(
    Guid ItemId,
    DashboardNextUpKind Kind,
    string TypeKey,
    string Title,
    DateTime StartLocal,
    string StartTimeZoneId,
    DateTimeOffset StartsAtUtc,
    DateTimeOffset? EndsAtUtc);

/// <summary>What needs the traveler: pending inbox drafts and unassigned items on editable, unfinished trips.</summary>
public sealed record DashboardAttention(
    int DraftCount,
    int UnassignedItemCount,
    int UnassignedTripCount,
    Guid? FirstUnassignedTripId,
    string? FirstUnassignedTripName);
