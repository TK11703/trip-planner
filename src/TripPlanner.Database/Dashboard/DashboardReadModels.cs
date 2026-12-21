namespace TripPlanner.Database.Dashboard;

/// <summary>Plain facts the dashboard rules need. These records never leave the API project.</summary>
public sealed record DashboardFacts(
    IReadOnlyList<DashboardTripFact> Trips,
    int PendingDraftCount,
    string? ProfileTimeZoneId);

/// <summary>One row per accessible trip. AccessLevel is "owner", "collaborator" or "viewer".</summary>
public sealed record DashboardTripFact
{
    public Guid TripId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public DateOnly StartDate { get; init; }
    public DateOnly EndDate { get; init; }
    public DateTimeOffset UpdatedAtUtc { get; init; }
    public string AccessLevel { get; init; } = "viewer";
    public int ItemCount { get; init; }
    public int PlannedItemCount { get; init; }
    public int UnassignedItemCount { get; init; }
    public string? StayStartZoneId { get; init; }
    public string? TravelEndZoneId { get; init; }
    public string? ItemStartZoneId { get; init; }
    public DateTimeOffset? NextUnfinishedStartUtc { get; init; }
}

/// <summary>An unfinished tracked item or travel leg. Kind is "item" or "leg".</summary>
public sealed record DashboardNextUpRow
{
    public Guid ItemId { get; init; }
    public string Kind { get; init; } = "item";
    public string TypeKey { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public DateTime StartLocal { get; init; }
    public string StartTimeZoneId { get; init; } = string.Empty;
    public DateTimeOffset StartsAtUtc { get; init; }
    public DateTimeOffset? EndsAtUtc { get; init; }
}
