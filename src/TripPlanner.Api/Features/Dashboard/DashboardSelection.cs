using TripPlanner.Contracts.Dashboard;
using TripPlanner.Contracts.Trips;
using TripPlanner.Database.Dashboard;
using TripPlanner.Database.TripSharing;

namespace TripPlanner.Api.Features.Dashboard;

/// <summary>A trip's read facts together with its evaluated zone, day and standing.</summary>
public sealed record DashboardEvaluatedTrip(DashboardTripFact Fact, DashboardTripTiming Timing);

/// <summary>Pure selection and aggregation rules: the Now trip, the order of the other trips, and the
/// attention counts. Every ordering ends in the ordinal text order of the trip id so the answer is the same on
/// every load and matches PostgreSQL's uuid order (which <see cref="Guid.CompareTo(Guid)"/> does not).</summary>
public static class DashboardSelection
{
    public static IComparer<Guid> TripIdComparer { get; } = Comparer<Guid>.Create(CompareTripIds);

    public static int CompareTripIds(Guid left, Guid right)
        => string.CompareOrdinal(left.ToString("D"), right.ToString("D"));

    public static bool CanEdit(DashboardTripFact trip) => trip.AccessLevel is "owner" or "collaborator";

    /// <summary>In progress first (by the next unfinished item, then the latest start, earliest end); otherwise the
    /// earliest upcoming trip; never a past trip.</summary>
    public static DashboardEvaluatedTrip? PickNow(IEnumerable<DashboardEvaluatedTrip> trips)
    {
        var all = trips as IReadOnlyCollection<DashboardEvaluatedTrip> ?? trips.ToList();

        var inProgress = all
            .Where(t => t.Timing.Standing == DashboardTripStanding.InProgress)
            .OrderBy(t => t.Fact.NextUnfinishedStartUtc is null)
            .ThenBy(t => t.Fact.NextUnfinishedStartUtc)
            .ThenByDescending(t => t.Fact.StartDate)
            .ThenBy(t => t.Fact.EndDate)
            .ThenBy(t => t.Fact.TripId, TripIdComparer)
            .FirstOrDefault();
        if (inProgress is not null) return inProgress;

        return all
            .Where(t => t.Timing.Standing == DashboardTripStanding.Upcoming)
            .OrderBy(t => t.Fact.StartDate)
            .ThenBy(t => t.Fact.TripId, TripIdComparer)
            .FirstOrDefault();
    }

    /// <summary>Every trip except the Now trip: in progress, then upcoming, then past, truncated to the limit.</summary>
    public static IReadOnlyList<TripSummary> OtherTrips(IEnumerable<DashboardEvaluatedTrip> trips, Guid? nowTripId, int limit)
    {
        var rest = trips.Where(t => t.Fact.TripId != nowTripId);

        var inProgress = rest
            .Where(t => t.Timing.Standing == DashboardTripStanding.InProgress)
            .OrderBy(t => t.Fact.StartDate)
            .ThenBy(t => t.Fact.TripId, TripIdComparer);
        var upcoming = rest
            .Where(t => t.Timing.Standing == DashboardTripStanding.Upcoming)
            .OrderBy(t => t.Fact.StartDate)
            .ThenBy(t => t.Fact.TripId, TripIdComparer);
        var past = rest
            .Where(t => t.Timing.Standing == DashboardTripStanding.Past)
            .OrderByDescending(t => t.Fact.EndDate)
            .ThenBy(t => t.Fact.TripId, TripIdComparer);

        return inProgress.Concat(upcoming).Concat(past)
            .Take(Math.Max(limit, 0))
            .Select(t => ToSummary(t.Fact))
            .ToArray();
    }

    public static DashboardAttention Attention(IEnumerable<DashboardEvaluatedTrip> trips, int draftCount)
    {
        var eligible = trips
            .Where(t => CanEdit(t.Fact)
                && t.Timing.Standing != DashboardTripStanding.Past
                && t.Fact.UnassignedItemCount > 0)
            .ToList();

        var first = eligible
            .OrderBy(t => t.Timing.Standing == DashboardTripStanding.InProgress ? 0 : 1)
            .ThenBy(t => t.Fact.StartDate)
            .ThenBy(t => t.Fact.TripId, TripIdComparer)
            .FirstOrDefault();

        return new DashboardAttention(
            draftCount,
            eligible.Sum(t => t.Fact.UnassignedItemCount),
            eligible.Count,
            first?.Fact.TripId,
            first?.Fact.Name);
    }

    public static TripSummary ToSummary(DashboardTripFact fact) => new(
        fact.TripId,
        fact.Name,
        fact.StartDate,
        fact.EndDate,
        fact.UpdatedAtUtc,
        fact.ItemCount,
        TripAccessLevels.Parse(fact.AccessLevel),
        fact.AccessLevel == "owner",
        fact.Description);
}
