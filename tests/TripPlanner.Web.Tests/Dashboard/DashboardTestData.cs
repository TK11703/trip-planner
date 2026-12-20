using TripPlanner.Contracts.Dashboard;
using TripPlanner.Contracts.Trips;

namespace TripPlanner.Web.Tests.Dashboard;

/// <summary>Builders for dashboard responses used by the component and page tests.</summary>
internal static class DashboardTestData
{
    public static readonly Guid NowTripId = Guid.Parse("7a0b8d6e-0000-4000-8000-000000000001");

    public static DashboardNextUpItem Item(
        string title = "Dinner",
        string typeKey = "reservation",
        DashboardNextUpKind kind = DashboardNextUpKind.TrackedItem,
        string zone = "America/New_York",
        DateTime? local = null) => new(
            Guid.NewGuid(), kind, typeKey, title,
            local ?? new DateTime(2027, 3, 14, 19, 0, 0), zone,
            new DateTimeOffset(2027, 3, 14, 23, 0, 0, TimeSpan.Zero), null);

    public static DashboardNowTrip InProgress(
        string name = "Tokyo spring",
        int day = 3,
        int total = 8,
        IReadOnlyList<DashboardNextUpItem>? nextUp = null,
        int planned = 3,
        bool canAdd = true,
        TripAccessLevel access = TripAccessLevel.Owner) => new(
            NowTripId, name, new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 8), "Asia/Tokyo",
            DashboardTripPhase.InProgress, day, total, null, access, access == TripAccessLevel.Owner, canAdd, planned,
            nextUp ?? new[] { Item() });

    public static DashboardNowTrip Upcoming(
        string name = "Lisbon in May",
        int daysUntil = 12,
        IReadOnlyList<DashboardNextUpItem>? nextUp = null,
        int planned = 3,
        bool canAdd = true) => new(
            NowTripId, name, new DateOnly(2027, 5, 2), new DateOnly(2027, 5, 9), "Europe/Lisbon",
            DashboardTripPhase.Upcoming, null, 8, daysUntil, TripAccessLevel.Owner, true, canAdd, planned,
            nextUp ?? new[] { Item() });

    public static TripSummary Trip(
        string name = "Lisbon",
        TripAccessLevel access = TripAccessLevel.Owner,
        int items = 5,
        string? description = null) => new(
            Guid.NewGuid(), name, new DateOnly(2027, 5, 2), new DateOnly(2027, 5, 9),
            new DateTimeOffset(2027, 3, 1, 12, 0, 0, TimeSpan.Zero), items, access, access == TripAccessLevel.Owner, description);

    public static DashboardAttention NoAttention() => new(0, 0, 0, null, null);

    public static DashboardAttention Attention(int drafts = 0, int items = 0, int trips = 0, Guid? firstTrip = null)
        => new(drafts, items, trips, items > 0 ? firstTrip ?? NowTripId : null, items > 0 ? "Tokyo spring" : null);

    public static DashboardSummaryResponse Summary(
        DashboardNowTrip? now = null,
        DashboardAttention? attention = null,
        IReadOnlyList<TripSummary>? others = null,
        int? total = null) => new(
            new DateTimeOffset(2027, 3, 14, 23, 0, 0, TimeSpan.Zero),
            now,
            attention ?? NoAttention(),
            others ?? Array.Empty<TripSummary>(),
            total ?? (others?.Count ?? 0) + (now is null ? 0 : 1));
}
