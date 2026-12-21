using TripPlanner.Contracts.Common;
using TripPlanner.Contracts.Dashboard;
using TripPlanner.Database.Dashboard;
using TripPlanner.Database.TripSharing;

namespace TripPlanner.Api.Features.Dashboard;

public interface IDashboardSummaryService
{
    /// <summary>Builds the whole dashboard summary. <paramref name="userId"/> and <paramref name="callerEmail"/> must
    /// come from the validated claims; <paramref name="tripLimit"/> is already coerced to 1..12.</summary>
    Task<DashboardSummaryResponse> GetSummaryAsync(string userId, string? callerEmail, int tripLimit, CancellationToken cancellationToken);
}

public sealed class DashboardSummaryService : IDashboardSummaryService
{
    public const int NextUpTake = 3;

    private readonly IDashboardReadRepository _repository;
    private readonly IClock _clock;

    public DashboardSummaryService(IDashboardReadRepository repository, IClock clock)
    {
        _repository = repository;
        _clock = clock;
    }

    public async Task<DashboardSummaryResponse> GetSummaryAsync(
        string userId, string? callerEmail, int tripLimit, CancellationToken cancellationToken)
    {
        var nowUtc = _clock.UtcNow.ToUniversalTime();
        var facts = await _repository.GetFactsAsync(userId, callerEmail, nowUtc, cancellationToken);

        var trips = facts.Trips
            .Select(t => new DashboardEvaluatedTrip(t, DashboardTimeRules.Evaluate(t, facts.ProfileTimeZoneId, nowUtc)))
            .ToArray();

        var now = DashboardSelection.PickNow(trips);
        DashboardNowTrip? nowTrip = null;
        if (now is not null)
        {
            var rows = await _repository.GetNextUpAsync(userId, callerEmail, now.Fact.TripId, nowUtc, NextUpTake, cancellationToken);
            nowTrip = ToNowTrip(now, rows);
        }

        return new DashboardSummaryResponse(
            nowUtc,
            nowTrip,
            DashboardSelection.Attention(trips, facts.PendingDraftCount),
            DashboardSelection.OtherTrips(trips, nowTrip?.TripId, tripLimit),
            trips.Length);
    }

    private static DashboardNowTrip ToNowTrip(DashboardEvaluatedTrip trip, IReadOnlyList<DashboardNextUpRow> rows)
    {
        var fact = trip.Fact;
        var timing = trip.Timing;
        return new DashboardNowTrip(
            fact.TripId,
            fact.Name,
            fact.StartDate,
            fact.EndDate,
            timing.ZoneId,
            timing.Standing == DashboardTripStanding.InProgress ? DashboardTripPhase.InProgress : DashboardTripPhase.Upcoming,
            timing.DayNumber,
            timing.TotalDays,
            timing.DaysUntilStart,
            TripAccessLevels.Parse(fact.AccessLevel),
            fact.AccessLevel == "owner",
            DashboardSelection.CanEdit(fact),
            fact.PlannedItemCount,
            rows.Select(ToNextUp).ToArray());
    }

    private static DashboardNextUpItem ToNextUp(DashboardNextUpRow row) => new(
        row.ItemId,
        row.Kind == "leg" ? DashboardNextUpKind.TravelLeg : DashboardNextUpKind.TrackedItem,
        row.TypeKey,
        row.Title,
        row.StartLocal,
        row.StartTimeZoneId,
        row.StartsAtUtc,
        row.EndsAtUtc);
}
