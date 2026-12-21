using System.Text.Json;
using System.Text.Json.Nodes;
using TripPlanner.Contracts.Dashboard;
using TripPlanner.Contracts.Trips;

namespace TripPlanner.Api.Tests.Dashboard;

public sealed class DashboardContractsTests
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    private static DashboardSummaryResponse Sample(bool withNowTrip = true) => new(
        new DateTimeOffset(2027, 3, 14, 23, 0, 0, TimeSpan.Zero),
        withNowTrip
            ? new DashboardNowTrip(
                Guid.Parse("7a0b8d6e-0000-4000-8000-000000000001"),
                "Tokyo spring",
                new DateOnly(2027, 3, 15),
                new DateOnly(2027, 3, 22),
                "Asia/Tokyo",
                DashboardTripPhase.InProgress,
                DayNumber: 1,
                TotalDays: 8,
                DaysUntilStart: null,
                TripAccessLevel.Owner,
                IsOwner: true,
                CanAddItems: true,
                PlannedItemCount: 7,
                new[]
                {
                    new DashboardNextUpItem(
                        Guid.Parse("c1f00000-0000-4000-8000-000000000002"),
                        DashboardNextUpKind.TravelLeg,
                        "flight",
                        "JFK to HND",
                        new DateTime(2027, 3, 14, 13, 25, 0),
                        "America/New_York",
                        new DateTimeOffset(2027, 3, 14, 17, 25, 0, TimeSpan.Zero),
                        EndsAtUtc: null)
                })
            : null,
        new DashboardAttention(3, 2, 1, Guid.Parse("7a0b8d6e-0000-4000-8000-000000000001"), "Tokyo spring"),
        new[]
        {
            new TripSummary(Guid.NewGuid(), "Lisbon", new DateOnly(2027, 5, 2), new DateOnly(2027, 5, 9),
                new DateTimeOffset(2027, 3, 1, 12, 0, 0, TimeSpan.Zero), 5, TripAccessLevel.Collaborator, false, "Pastel de nata research.")
        },
        4);

    [Fact]
    public void Serializes_CamelCase_WithStringEnums_AndNumericAccessLevel()
    {
        var json = JsonNode.Parse(JsonSerializer.Serialize(Sample(), Web))!.AsObject();

        Assert.Equal("2027-03-14T23:00:00+00:00", json["generatedAtUtc"]!.GetValue<string>());
        var now = json["nowTrip"]!.AsObject();
        Assert.Equal("inProgress", now["phase"]!.GetValue<string>());
        Assert.Equal(0, now["accessLevel"]!.GetValue<int>());
        Assert.Equal("2027-03-15", now["startDate"]!.GetValue<string>());
        Assert.Null(now["daysUntilStart"]);
        Assert.Equal(1, now["dayNumber"]!.GetValue<int>());

        var next = now["nextUp"]!.AsArray()[0]!.AsObject();
        Assert.Equal("travelLeg", next["kind"]!.GetValue<string>());
        Assert.Equal("2027-03-14T13:25:00", next["startLocal"]!.GetValue<string>());
        Assert.Null(next["endsAtUtc"]);

        Assert.Equal(1, json["otherTrips"]!.AsArray()[0]!["accessLevel"]!.GetValue<int>());
        Assert.Equal(4, json["totalTripCount"]!.GetValue<int>());
    }

    [Fact]
    public void RoundTrips_WithNullNowTripAndNullableFields()
    {
        var original = Sample(withNowTrip: false);

        var copy = JsonSerializer.Deserialize<DashboardSummaryResponse>(JsonSerializer.Serialize(original, Web), Web)!;

        Assert.Null(copy.NowTrip);
        Assert.Equal(original.Attention, copy.Attention);
        Assert.Equal(original.TotalTripCount, copy.TotalTripCount);
        Assert.Equal(original.OtherTrips[0], copy.OtherTrips[0]);
    }

    [Fact]
    public void RoundTrips_NowTripWithDaysAndNullEnd()
    {
        var original = Sample();

        var copy = JsonSerializer.Deserialize<DashboardSummaryResponse>(JsonSerializer.Serialize(original, Web), Web)!;

        Assert.Equal(DashboardTripPhase.InProgress, copy.NowTrip!.Phase);
        Assert.Equal(1, copy.NowTrip.DayNumber);
        Assert.Null(copy.NowTrip.DaysUntilStart);
        Assert.Equal(DashboardNextUpKind.TravelLeg, copy.NowTrip.NextUp[0].Kind);
        Assert.Null(copy.NowTrip.NextUp[0].EndsAtUtc);
        Assert.Equal(original.NowTrip!.NextUp[0].StartsAtUtc, copy.NowTrip.NextUp[0].StartsAtUtc);
    }

    [Fact]
    public void UpcomingPhase_SerializesAsString()
    {
        var json = JsonSerializer.Serialize(DashboardTripPhase.Upcoming, Web);

        Assert.Equal("\"upcoming\"", json);
        Assert.Equal("\"trackedItem\"", JsonSerializer.Serialize(DashboardNextUpKind.TrackedItem, Web));
    }

    [Fact]
    public void DashboardTypes_ExposeNoUserOwnerOrEmailProperty()
    {
        var types = typeof(DashboardSummaryResponse).Assembly.GetTypes()
            .Where(t => t.Namespace == typeof(DashboardSummaryResponse).Namespace);

        var offenders = types
            .SelectMany(t => t.GetProperties().Select(p => $"{t.Name}.{p.Name}"))
            .Where(name =>
            {
                var property = name[(name.IndexOf('.') + 1)..];
                return property.Contains("UserId", StringComparison.OrdinalIgnoreCase)
                    || property.Contains("OwnerId", StringComparison.OrdinalIgnoreCase)
                    || property.Contains("Email", StringComparison.OrdinalIgnoreCase);
            })
            .ToArray();

        Assert.Empty(offenders);
    }
}
