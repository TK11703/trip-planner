using TripPlanner.Api.Features.Dashboard;
using TripPlanner.Contracts.Trips;
using TripPlanner.Database.Dashboard;

namespace TripPlanner.Api.Tests.Dashboard;

public sealed class DashboardSelectionTests
{
    private static readonly DateTimeOffset Now = new(2027, 6, 10, 12, 0, 0, TimeSpan.Zero);

    private static Guid Id(int n) => new($"{n:x8}-0000-4000-8000-000000000000");

    private static DashboardEvaluatedTrip Trip(
        int id,
        DashboardTripStanding standing,
        string start = "2027-06-01",
        string end = "2027-06-20",
        DateTimeOffset? nextUnfinished = null,
        string access = "owner",
        int unassigned = 0,
        string name = "Trip")
    {
        var fact = new DashboardTripFact
        {
            TripId = Id(id),
            Name = $"{name} {id}",
            StartDate = DateOnly.Parse(start, System.Globalization.CultureInfo.InvariantCulture),
            EndDate = DateOnly.Parse(end, System.Globalization.CultureInfo.InvariantCulture),
            UpdatedAtUtc = Now,
            AccessLevel = access,
            ItemCount = 3,
            PlannedItemCount = 2,
            UnassignedItemCount = unassigned,
            NextUnfinishedStartUtc = nextUnfinished
        };
        return new DashboardEvaluatedTrip(fact, new DashboardTripTiming("UTC", DateOnly.FromDateTime(Now.UtcDateTime), standing, 20, null, null));
    }

    private static Guid[] Ids(IEnumerable<TripSummary> trips) => trips.Select(t => t.TripId).ToArray();

    // Now trip selection.

    [Fact]
    public void PickNow_Empty_IsNull() => Assert.Null(DashboardSelection.PickNow(Array.Empty<DashboardEvaluatedTrip>()));

    [Fact]
    public void PickNow_InProgress_BeatsAnUpcomingTripStartingTomorrow()
    {
        var picked = DashboardSelection.PickNow(new[]
        {
            Trip(1, DashboardTripStanding.Upcoming, start: "2027-06-11"),
            Trip(2, DashboardTripStanding.InProgress)
        });

        Assert.Equal(Id(2), picked!.Fact.TripId);
    }

    [Fact]
    public void PickNow_Overlap_PicksTheEarliestNextUnfinishedItem()
    {
        var picked = DashboardSelection.PickNow(new[]
        {
            Trip(1, DashboardTripStanding.InProgress, nextUnfinished: Now.AddHours(5)),
            Trip(2, DashboardTripStanding.InProgress, nextUnfinished: Now.AddHours(1)),
            Trip(3, DashboardTripStanding.InProgress, nextUnfinished: Now.AddHours(3))
        });

        Assert.Equal(Id(2), picked!.Fact.TripId);
    }

    [Fact]
    public void PickNow_ATripWithAnUnfinishedItem_RanksBeforeOneWithNone()
    {
        var picked = DashboardSelection.PickNow(new[]
        {
            Trip(1, DashboardTripStanding.InProgress, start: "2027-06-09", nextUnfinished: null),
            Trip(2, DashboardTripStanding.InProgress, start: "2027-06-01", nextUnfinished: Now.AddDays(30))
        });

        Assert.Equal(Id(2), picked!.Fact.TripId);
    }

    [Fact]
    public void PickNow_NoUnfinishedItems_FallsToLatestStart_ThenEarliestEnd_ThenId()
    {
        var latestStart = DashboardSelection.PickNow(new[]
        {
            Trip(1, DashboardTripStanding.InProgress, start: "2027-06-01", end: "2027-06-12"),
            Trip(2, DashboardTripStanding.InProgress, start: "2027-06-05", end: "2027-06-30")
        });
        Assert.Equal(Id(2), latestStart!.Fact.TripId);

        var earliestEnd = DashboardSelection.PickNow(new[]
        {
            Trip(1, DashboardTripStanding.InProgress, start: "2027-06-05", end: "2027-06-30"),
            Trip(2, DashboardTripStanding.InProgress, start: "2027-06-05", end: "2027-06-15")
        });
        Assert.Equal(Id(2), earliestEnd!.Fact.TripId);

        var byId = DashboardSelection.PickNow(new[]
        {
            Trip(9, DashboardTripStanding.InProgress, start: "2027-06-05", end: "2027-06-15"),
            Trip(4, DashboardTripStanding.InProgress, start: "2027-06-05", end: "2027-06-15")
        });
        Assert.Equal(Id(4), byId!.Fact.TripId);
    }

    [Fact]
    public void PickNow_Upcoming_IsTheEarliestStart_ThenId()
    {
        var picked = DashboardSelection.PickNow(new[]
        {
            Trip(1, DashboardTripStanding.Upcoming, start: "2027-07-10"),
            Trip(3, DashboardTripStanding.Upcoming, start: "2027-07-01"),
            Trip(2, DashboardTripStanding.Upcoming, start: "2027-07-01")
        });

        Assert.Equal(Id(2), picked!.Fact.TripId);
    }

    [Fact]
    public void PickNow_PastTrips_AreNeverChosen()
    {
        Assert.Null(DashboardSelection.PickNow(new[]
        {
            Trip(1, DashboardTripStanding.Past, start: "2027-05-01", end: "2027-05-09")
        }));
    }

    // The id comparer.

    [Fact]
    public void TripIdComparer_FollowsOrdinalTextOrder_IncludingHighBitFields()
    {
        var ids = new[]
        {
            "80000000-0000-0000-0000-000000000000", "00000001-0000-0000-0000-000000000000",
            "00000000-8000-0000-0000-000000000000", "00000000-0000-8000-0000-000000000000",
            "00000000-0000-0000-8000-000000000000", "00000000-0000-0000-0000-000000000001",
            "ffffffff-ffff-ffff-ffff-ffffffffffff", "0a000000-0000-0000-0000-000000000000"
        }.Select(Guid.Parse).ToArray();

        var byComparer = ids.OrderBy(i => i, DashboardSelection.TripIdComparer).Select(i => i.ToString("D"));
        var byText = ids.Select(i => i.ToString("D")).OrderBy(s => s, StringComparer.Ordinal);

        Assert.Equal(byText, byComparer);
    }

    [Fact]
    public void TripIdComparer_ComparesCanonicalLowercaseText()
    {
        var low = Guid.Parse("0a000000-0000-0000-0000-000000000000");
        var high = Guid.Parse("f0000000-0000-0000-0000-000000000000");

        Assert.True(DashboardSelection.CompareTripIds(low, high) < 0);
        Assert.True(DashboardSelection.CompareTripIds(high, low) > 0);
        Assert.Equal(0, DashboardSelection.CompareTripIds(low, low));
    }

    // The trips area.

    [Fact]
    public void OtherTrips_OrdersInProgress_ThenUpcoming_ThenPast_WithinGroupRules()
    {
        var trips = new[]
        {
            Trip(1, DashboardTripStanding.Past, start: "2027-01-01", end: "2027-01-05"),
            Trip(2, DashboardTripStanding.Past, start: "2027-03-01", end: "2027-03-05"),
            Trip(3, DashboardTripStanding.Upcoming, start: "2027-09-01"),
            Trip(4, DashboardTripStanding.Upcoming, start: "2027-07-01"),
            Trip(5, DashboardTripStanding.InProgress, start: "2027-06-05"),
            Trip(6, DashboardTripStanding.InProgress, start: "2027-06-01")
        };

        var result = DashboardSelection.OtherTrips(trips, nowTripId: null, limit: 12);

        Assert.Equal(new[] { Id(6), Id(5), Id(4), Id(3), Id(2), Id(1) }, Ids(result));
    }

    [Fact]
    public void OtherTrips_ExcludesTheNowTrip_AndTruncatesToTheLimit()
    {
        var trips = Enumerable.Range(1, 10)
            .Select(i => Trip(i, DashboardTripStanding.Upcoming, start: $"2027-07-{i:00}"))
            .ToArray();

        var result = DashboardSelection.OtherTrips(trips, nowTripId: Id(1), limit: 6);

        Assert.Equal(6, result.Count);
        Assert.DoesNotContain(Id(1), Ids(result));
        Assert.Equal(Id(2), result[0].TripId);
        Assert.Equal(Ids(result).Distinct().Count(), result.Count);
    }

    [Fact]
    public void OtherTrips_SameStart_BreaksTiesById_AndIsStableOnRepeats()
    {
        var trips = new[]
        {
            Trip(9, DashboardTripStanding.Upcoming, start: "2027-07-01"),
            Trip(3, DashboardTripStanding.Upcoming, start: "2027-07-01"),
            Trip(5, DashboardTripStanding.Upcoming, start: "2027-07-01")
        };

        var first = Ids(DashboardSelection.OtherTrips(trips, null, 6));
        var second = Ids(DashboardSelection.OtherTrips(trips.Reverse().ToArray(), null, 6));

        Assert.Equal(new[] { Id(3), Id(5), Id(9) }, first);
        Assert.Equal(first, second);
    }

    [Fact]
    public void OtherTrips_ProjectsTheTripsListShape()
    {
        var trip = Trip(1, DashboardTripStanding.Upcoming, access: "collaborator");

        var summary = Assert.Single(DashboardSelection.OtherTrips(new[] { trip }, null, 6));

        Assert.Equal(TripAccessLevel.Collaborator, summary.AccessLevel);
        Assert.False(summary.IsOwner);
        Assert.Equal(3, summary.ItemCount);
        Assert.Equal(trip.Fact.Name, summary.Name);
    }

    [Fact]
    public void OtherTrips_OnlyTheNowTrip_IsEmpty()
    {
        var only = Trip(1, DashboardTripStanding.InProgress);

        Assert.Empty(DashboardSelection.OtherTrips(new[] { only }, only.Fact.TripId, 6));
    }

    // Attention.

    [Fact]
    public void Attention_ViewerTrips_AreExcluded()
    {
        var result = DashboardSelection.Attention(new[]
        {
            Trip(1, DashboardTripStanding.InProgress, access: "viewer", unassigned: 4)
        }, draftCount: 0);

        Assert.Equal(0, result.UnassignedItemCount);
        Assert.Equal(0, result.UnassignedTripCount);
        Assert.Null(result.FirstUnassignedTripId);
        Assert.Null(result.FirstUnassignedTripName);
    }

    [Theory]
    [InlineData("owner")]
    [InlineData("collaborator")]
    public void Attention_OwnerAndCollaboratorTrips_Count(string access)
    {
        var result = DashboardSelection.Attention(new[]
        {
            Trip(1, DashboardTripStanding.Upcoming, access: access, unassigned: 2)
        }, draftCount: 5);

        Assert.Equal(5, result.DraftCount);
        Assert.Equal(2, result.UnassignedItemCount);
        Assert.Equal(1, result.UnassignedTripCount);
    }

    [Fact]
    public void Attention_PastTrips_AreExcluded()
    {
        var result = DashboardSelection.Attention(new[]
        {
            Trip(1, DashboardTripStanding.Past, unassigned: 9),
            Trip(2, DashboardTripStanding.Upcoming, unassigned: 1)
        }, 0);

        Assert.Equal(1, result.UnassignedItemCount);
        Assert.Equal(1, result.UnassignedTripCount);
        Assert.Equal(Id(2), result.FirstUnassignedTripId);
    }

    [Fact]
    public void Attention_SumsAcrossTrips_AndCountsTrips()
    {
        var result = DashboardSelection.Attention(new[]
        {
            Trip(1, DashboardTripStanding.Upcoming, unassigned: 3),
            Trip(2, DashboardTripStanding.InProgress, unassigned: 2),
            Trip(3, DashboardTripStanding.Upcoming, unassigned: 0)
        }, 0);

        Assert.Equal(5, result.UnassignedItemCount);
        Assert.Equal(2, result.UnassignedTripCount);
    }

    [Fact]
    public void Attention_FirstAffectedTrip_IsInProgressFirst_ThenEarliestStart_ThenId()
    {
        var inProgressFirst = DashboardSelection.Attention(new[]
        {
            Trip(1, DashboardTripStanding.Upcoming, start: "2027-06-11", unassigned: 1),
            Trip(2, DashboardTripStanding.InProgress, start: "2027-06-09", unassigned: 1)
        }, 0);
        Assert.Equal(Id(2), inProgressFirst.FirstUnassignedTripId);

        var earliest = DashboardSelection.Attention(new[]
        {
            Trip(1, DashboardTripStanding.Upcoming, start: "2027-08-01", unassigned: 1),
            Trip(2, DashboardTripStanding.Upcoming, start: "2027-07-01", unassigned: 1, name: "Earlier")
        }, 0);
        Assert.Equal(Id(2), earliest.FirstUnassignedTripId);
        Assert.Equal("Earlier 2", earliest.FirstUnassignedTripName);

        var byId = DashboardSelection.Attention(new[]
        {
            Trip(8, DashboardTripStanding.Upcoming, start: "2027-07-01", unassigned: 1),
            Trip(3, DashboardTripStanding.Upcoming, start: "2027-07-01", unassigned: 1)
        }, 0);
        Assert.Equal(Id(3), byId.FirstUnassignedTripId);
    }

    [Fact]
    public void Attention_Zero_HasNullFirstTripFields()
    {
        var result = DashboardSelection.Attention(Array.Empty<DashboardEvaluatedTrip>(), 0);

        Assert.Equal(0, result.DraftCount);
        Assert.Equal(0, result.UnassignedItemCount);
        Assert.Equal(0, result.UnassignedTripCount);
        Assert.Null(result.FirstUnassignedTripId);
        Assert.Null(result.FirstUnassignedTripName);
    }
}
