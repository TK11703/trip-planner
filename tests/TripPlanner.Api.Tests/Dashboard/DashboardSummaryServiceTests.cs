using TripPlanner.Api.Features.Dashboard;
using TripPlanner.Contracts.Common;
using TripPlanner.Contracts.Dashboard;
using TripPlanner.Contracts.Trips;
using TripPlanner.Database.Dashboard;

namespace TripPlanner.Api.Tests.Dashboard;

public sealed class DashboardSummaryServiceTests
{
    private static readonly DateTimeOffset Now = new(2027, 6, 10, 12, 0, 0, TimeSpan.FromHours(2));

    private sealed class FixedClock(DateTimeOffset now) : IClock
    {
        public DateTimeOffset UtcNow => now;
    }

    private sealed class FakeRepository : IDashboardReadRepository
    {
        public DashboardFacts Facts { get; set; } = new([], 0, null);
        public IReadOnlyList<DashboardNextUpRow> NextUp { get; set; } = [];
        public int FactsCalls { get; private set; }
        public List<(string User, string? Email, Guid TripId, DateTimeOffset Now, int Take)> NextUpCalls { get; } = [];
        public DateTimeOffset? FactsNow { get; private set; }

        public Task<DashboardFacts> GetFactsAsync(string userId, string? callerEmail, DateTimeOffset nowUtc, CancellationToken cancellationToken)
        {
            FactsCalls++;
            FactsNow = nowUtc;
            return Task.FromResult(Facts);
        }

        public Task<IReadOnlyList<DashboardNextUpRow>> GetNextUpAsync(
            string userId, string? callerEmail, Guid tripId, DateTimeOffset nowUtc, int take, CancellationToken cancellationToken)
        {
            NextUpCalls.Add((userId, callerEmail, tripId, nowUtc, take));
            return Task.FromResult(NextUp);
        }
    }

    private static DashboardTripFact Fact(
        int n,
        string start = "2027-06-08",
        string end = "2027-06-14",
        string access = "owner",
        string? stayZone = "UTC",
        int items = 4,
        int planned = 3,
        int unassigned = 0) => new()
    {
        TripId = new Guid($"{n:x8}-0000-4000-8000-000000000000"),
        Name = $"Trip {n}",
        StartDate = DateOnly.Parse(start, System.Globalization.CultureInfo.InvariantCulture),
        EndDate = DateOnly.Parse(end, System.Globalization.CultureInfo.InvariantCulture),
        UpdatedAtUtc = Now,
        AccessLevel = access,
        ItemCount = items,
        PlannedItemCount = planned,
        UnassignedItemCount = unassigned,
        StayStartZoneId = stayZone
    };

    private static DashboardSummaryService Service(FakeRepository repo) => new(repo, new FixedClock(Now));

    [Fact]
    public async Task NoTrips_IsOneRepositoryCall_NoNextUpCall_AndAnEmptyResponse()
    {
        var repo = new FakeRepository { Facts = new([], 2, null) };

        var summary = await Service(repo).GetSummaryAsync("u", null, 6, default);

        Assert.Equal(1, repo.FactsCalls);
        Assert.Empty(repo.NextUpCalls);
        Assert.Null(summary.NowTrip);
        Assert.Empty(summary.OtherTrips);
        Assert.Equal(0, summary.TotalTripCount);
        Assert.Equal(2, summary.Attention.DraftCount);
    }

    [Fact]
    public async Task ANowTrip_GivesExactlyOneNextUpCall_ForThatTrip_WithTakeThree_AndAUtcNow()
    {
        var repo = new FakeRepository { Facts = new([Fact(1), Fact(2, start: "2027-07-01", end: "2027-07-05")], 0, null) };

        var summary = await Service(repo).GetSummaryAsync("caller", "c@example.test", 6, default);

        var call = Assert.Single(repo.NextUpCalls);
        Assert.Equal(summary.NowTrip!.TripId, call.TripId);
        Assert.Equal(3, call.Take);
        Assert.Equal("caller", call.User);
        Assert.Equal("c@example.test", call.Email);
        Assert.Equal(TimeSpan.Zero, call.Now.Offset);
        Assert.Equal(Now.ToUniversalTime(), call.Now);
        Assert.Equal(TimeSpan.Zero, repo.FactsNow!.Value.Offset);
    }

    [Theory]
    [InlineData("owner", true, true)]
    [InlineData("collaborator", false, true)]
    [InlineData("viewer", false, false)]
    public async Task CanAddItems_FollowsAccessLevel(string access, bool isOwner, bool canAdd)
    {
        var repo = new FakeRepository { Facts = new([Fact(1, access: access)], 0, null) };

        var now = (await Service(repo).GetSummaryAsync("u", null, 6, default)).NowTrip!;

        Assert.Equal(isOwner, now.IsOwner);
        Assert.Equal(canAdd, now.CanAddItems);
    }

    [Fact]
    public async Task FactsMapToTripSummary_WithTheTripsListItemCount()
    {
        var repo = new FakeRepository { Facts = new([Fact(1), Fact(2, start: "2027-08-01", end: "2027-08-02", items: 9, access: "collaborator")], 0, null) };

        var summary = await Service(repo).GetSummaryAsync("u", null, 6, default);

        var other = Assert.Single(summary.OtherTrips);
        Assert.Equal(9, other.ItemCount);
        Assert.Equal(TripAccessLevel.Collaborator, other.AccessLevel);
        Assert.False(other.IsOwner);
    }

    [Fact]
    public async Task TheResponseIsBounded_With500Trips()
    {
        var facts = Enumerable.Range(1, 500)
            .Select(i => Fact(i, start: "2027-07-01", end: "2027-07-05", unassigned: 1))
            .ToArray();
        var repo = new FakeRepository
        {
            Facts = new(facts, 0, null),
            NextUp = Enumerable.Range(1, 3).Select(i => new DashboardNextUpRow
            {
                ItemId = Guid.NewGuid(), Kind = "item", TypeKey = "event", Title = $"Item {i}",
                StartLocal = new DateTime(2027, 7, 1, 9, 0, 0), StartTimeZoneId = "UTC", StartsAtUtc = Now.AddDays(20)
            }).ToArray()
        };

        var summary = await Service(repo).GetSummaryAsync("u", null, 6, default);

        Assert.NotNull(summary.NowTrip);
        Assert.True(summary.NowTrip!.NextUp.Count <= 3);
        Assert.Equal(6, summary.OtherTrips.Count);
        Assert.Equal(500, summary.TotalTripCount);
        Assert.Equal(500, summary.Attention.UnassignedTripCount);
    }

    [Fact]
    public async Task TheLimitIsHonouredForTheOtherTrips()
    {
        var facts = Enumerable.Range(1, 20).Select(i => Fact(i, start: "2027-07-01", end: "2027-07-05")).ToArray();
        var repo = new FakeRepository { Facts = new(facts, 0, null) };

        Assert.Single((await Service(repo).GetSummaryAsync("u", null, 1, default)).OtherTrips);
        Assert.Equal(12, (await Service(repo).GetSummaryAsync("u", null, 12, default)).OtherTrips.Count);
    }

    [Fact]
    public async Task ZoneCandidates_AndTheProfileZone_ReachTheRules()
    {
        // 2027-06-10 14:00Z is already 06-11 in Auckland (UTC+12) but still 06-10 in Chicago (UTC-5).
        var instant = new DateTimeOffset(2027, 6, 10, 14, 0, 0, TimeSpan.Zero);
        var auckland = Fact(1, start: "2027-06-11", end: "2027-06-12", stayZone: "Pacific/Auckland");
        var chicago = Fact(2, start: "2027-06-11", end: "2027-06-12", stayZone: "America/Chicago");
        var repo = new FakeRepository { Facts = new([auckland, chicago], 0, null) };

        var summary = await new DashboardSummaryService(repo, new FixedClock(instant)).GetSummaryAsync("u", null, 6, default);

        Assert.Equal(DashboardTripPhase.InProgress, summary.NowTrip!.Phase);
        Assert.Equal(auckland.TripId, summary.NowTrip.TripId);
        Assert.Equal("Pacific/Auckland", summary.NowTrip.ReferenceTimeZoneId);
        Assert.Equal(1, summary.NowTrip.DayNumber);
        Assert.Equal(chicago.TripId, Assert.Single(summary.OtherTrips).TripId);

        var noLegs = new FakeRepository { Facts = new([Fact(3, start: "2027-06-11", end: "2027-06-12", stayZone: null)], 0, "Pacific/Auckland") };
        var viaProfile = await new DashboardSummaryService(noLegs, new FixedClock(instant)).GetSummaryAsync("u", null, 6, default);
        Assert.Equal("Pacific/Auckland", viaProfile.NowTrip!.ReferenceTimeZoneId);
        Assert.Equal(DashboardTripPhase.InProgress, viaProfile.NowTrip.Phase);
    }

    [Fact]
    public async Task TheInjectedClock_IsTheOnlySourceOfNow()
    {
        var repo = new FakeRepository { Facts = new([Fact(1, start: "2027-06-10", end: "2027-06-10")], 0, null) };

        var onTheDay = await new DashboardSummaryService(repo, new FixedClock(new DateTimeOffset(2027, 6, 10, 23, 59, 59, TimeSpan.Zero)))
            .GetSummaryAsync("u", null, 6, default);
        var dayAfter = await new DashboardSummaryService(repo, new FixedClock(new DateTimeOffset(2027, 6, 11, 0, 0, 0, TimeSpan.Zero)))
            .GetSummaryAsync("u", null, 6, default);

        Assert.NotNull(onTheDay.NowTrip);
        Assert.Equal(onTheDay.NowTrip!.TotalDays, onTheDay.NowTrip.DayNumber);
        Assert.Null(dayAfter.NowTrip);
        Assert.Single(dayAfter.OtherTrips);
        Assert.Equal(new DateTimeOffset(2027, 6, 11, 0, 0, 0, TimeSpan.Zero), dayAfter.GeneratedAtUtc);
    }

    [Fact]
    public async Task DayFields_MatchThePhaseInvariants()
    {
        var inProgress = new FakeRepository { Facts = new([Fact(1, start: "2027-06-08", end: "2027-06-14")], 0, null) };
        var upcoming = new FakeRepository { Facts = new([Fact(1, start: "2027-06-20", end: "2027-06-22")], 0, null) };

        var running = (await Service(inProgress).GetSummaryAsync("u", null, 6, default)).NowTrip!;
        var future = (await Service(upcoming).GetSummaryAsync("u", null, 6, default)).NowTrip!;

        Assert.Equal(DashboardTripPhase.InProgress, running.Phase);
        Assert.Equal(3, running.DayNumber);
        Assert.Null(running.DaysUntilStart);
        Assert.Equal(7, running.TotalDays);
        Assert.Equal(DashboardTripPhase.Upcoming, future.Phase);
        Assert.Null(future.DayNumber);
        Assert.Equal(10, future.DaysUntilStart);
    }

    [Fact]
    public async Task NextUpRows_MapKindAndFields()
    {
        var itemId = Guid.NewGuid();
        var legId = Guid.NewGuid();
        var repo = new FakeRepository
        {
            Facts = new([Fact(1)], 0, null),
            NextUp =
            [
                new DashboardNextUpRow { ItemId = legId, Kind = "leg", TypeKey = "flight", Title = "JFK to HND",
                    StartLocal = new DateTime(2027, 6, 10, 15, 0, 0), StartTimeZoneId = "America/New_York",
                    StartsAtUtc = Now.AddHours(2), EndsAtUtc = null },
                new DashboardNextUpRow { ItemId = itemId, Kind = "item", TypeKey = "reservation", Title = "Dinner",
                    StartLocal = new DateTime(2027, 6, 10, 19, 0, 0), StartTimeZoneId = "UTC",
                    StartsAtUtc = Now.AddHours(6), EndsAtUtc = Now.AddHours(8) }
            ]
        };

        var next = (await Service(repo).GetSummaryAsync("u", null, 6, default)).NowTrip!.NextUp;

        Assert.Equal(DashboardNextUpKind.TravelLeg, next[0].Kind);
        Assert.Equal("flight", next[0].TypeKey);
        Assert.Null(next[0].EndsAtUtc);
        Assert.Equal(DashboardNextUpKind.TrackedItem, next[1].Kind);
        Assert.Equal(Now.AddHours(8), next[1].EndsAtUtc);
        Assert.Equal(itemId, next[1].ItemId);
    }
}
