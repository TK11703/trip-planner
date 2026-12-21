using TripPlanner.Api.Features.Dashboard;
using TripPlanner.Contracts.Common;
using TripPlanner.Database.Dashboard;

namespace TripPlanner.Api.Tests.Dashboard;

public sealed class DashboardTimeRulesTests
{
    private static readonly string[] ZonesUnderTest =
    {
        "Asia/Tokyo", "America/New_York", "America/Chicago", "Pacific/Kiritimati", "Pacific/Honolulu", "Pacific/Auckland"
    };

    public static TheoryData<string> Zones() => new(ZonesUnderTest);

    [Theory]
    [MemberData(nameof(Zones))]
    public void NamedZones_AreSupportedOnThisRunner(string zoneId)
    {
        Assert.True(TimezoneOptions.IsSupported(zoneId), $"This runner has no time zone data for '{zoneId}'.");
    }

    private static DateOnly D(string iso) => DateOnly.Parse(iso, System.Globalization.CultureInfo.InvariantCulture);

    private static DateTimeOffset Utc(string iso)
        => DateTimeOffset.Parse(iso, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal);

    private static DashboardTripFact Trip(string zone, string start, string end) => new()
    {
        TripId = Guid.NewGuid(),
        Name = "Trip",
        StartDate = D(start),
        EndDate = D(end),
        StayStartZoneId = zone
    };

    // Rows 1 to 7 of data-model.md 4.3: zone, start, end, now (UTC), standing, day number, days until, total days.
    public static TheoryData<string, string, string, string, DashboardTripStanding, int?, int?, int> WorkedCases() => new()
    {
        { "Asia/Tokyo", "2027-03-15", "2027-03-22", "2027-03-14T23:00:00Z", DashboardTripStanding.InProgress, 1, null, 8 },
        { "America/New_York", "2027-03-14", "2027-03-18", "2027-03-14T23:00:00Z", DashboardTripStanding.InProgress, 1, null, 5 },
        { "America/New_York", "2027-03-15", "2027-03-18", "2027-03-15T03:59:59Z", DashboardTripStanding.Upcoming, null, 1, 4 },
        { "America/New_York", "2027-03-15", "2027-03-18", "2027-03-15T04:00:00Z", DashboardTripStanding.InProgress, 1, null, 4 },
        { "America/New_York", "2027-03-12", "2027-03-16", "2027-03-13T12:00:00Z", DashboardTripStanding.InProgress, 2, null, 5 },
        { "America/New_York", "2027-03-12", "2027-03-16", "2027-03-14T04:59:59Z", DashboardTripStanding.InProgress, 2, null, 5 },
        { "America/New_York", "2027-03-12", "2027-03-16", "2027-03-14T05:00:00Z", DashboardTripStanding.InProgress, 3, null, 5 },
        { "America/New_York", "2027-03-12", "2027-03-16", "2027-03-15T03:59:59Z", DashboardTripStanding.InProgress, 3, null, 5 },
        { "America/New_York", "2027-03-12", "2027-03-16", "2027-03-15T04:00:00Z", DashboardTripStanding.InProgress, 4, null, 5 },
        { "America/New_York", "2027-11-05", "2027-11-09", "2027-11-07T04:00:00Z", DashboardTripStanding.InProgress, 3, null, 5 },
        { "America/New_York", "2027-11-05", "2027-11-09", "2027-11-08T04:59:59Z", DashboardTripStanding.InProgress, 3, null, 5 },
        { "America/New_York", "2027-11-05", "2027-11-09", "2027-11-08T05:00:00Z", DashboardTripStanding.InProgress, 4, null, 5 },
        { "America/Chicago", "2027-06-10", "2027-06-10", "2027-06-10T15:00:00Z", DashboardTripStanding.InProgress, 1, null, 1 },
        { "Pacific/Kiritimati", "2027-06-11", "2027-06-12", "2027-06-10T10:00:00Z", DashboardTripStanding.InProgress, 1, null, 2 },
        { "Pacific/Kiritimati", "2027-06-11", "2027-06-12", "2027-06-10T09:59:59Z", DashboardTripStanding.Upcoming, null, 1, 2 },
        { "Pacific/Honolulu", "2027-06-09", "2027-06-09", "2027-06-10T09:59:00Z", DashboardTripStanding.InProgress, 1, null, 1 },
        { "Pacific/Honolulu", "2027-06-09", "2027-06-09", "2027-06-10T10:00:00Z", DashboardTripStanding.Past, null, null, 1 },
    };

    [Theory]
    [MemberData(nameof(WorkedCases))]
    public void Evaluate_MatchesTheWorkedTable(
        string zone, string start, string end, string now,
        DashboardTripStanding standing, int? dayNumber, int? daysUntil, int totalDays)
    {
        Assert.True(TimezoneOptions.IsSupported(zone), $"This runner has no time zone data for '{zone}'.");

        var timing = DashboardTimeRules.Evaluate(Trip(zone, start, end), profileZoneId: null, Utc(now));

        Assert.Equal(zone, timing.ZoneId);
        Assert.Equal(standing, timing.Standing);
        Assert.Equal(dayNumber, timing.DayNumber);
        Assert.Equal(daysUntil, timing.DaysUntilStart);
        Assert.Equal(totalDays, timing.TotalDays);
    }

    [Fact]
    public void TwoTrips_DisagreeAboutTheDate_AtOneInstant()
    {
        var now = Utc("2027-03-14T23:00:00Z");

        var tokyo = DashboardTimeRules.Evaluate(Trip("Asia/Tokyo", "2027-03-15", "2027-03-22"), null, now);
        var newYork = DashboardTimeRules.Evaluate(Trip("America/New_York", "2027-03-14", "2027-03-18"), null, now);

        Assert.Equal(D("2027-03-15"), tokyo.Today);
        Assert.Equal(D("2027-03-14"), newYork.Today);
    }

    [Theory]
    [InlineData(12)]
    [InlineData(2)]
    [InlineData(1)]
    [InlineData(412)]
    public void DaysUntilStart_CountsWholeCalendarDays(int daysAhead)
    {
        var today = D("2027-06-01");

        Assert.Equal(daysAhead, DashboardTimeRules.DaysUntilStart(today.AddDays(daysAhead), today));
        Assert.Equal(DashboardTripStanding.Upcoming, DashboardTimeRules.Phase(today.AddDays(daysAhead), today.AddDays(daysAhead + 3), today));
    }

    [Fact]
    public void LastDay_IsInProgress_WithDayNumberEqualToTotal()
    {
        var timing = DashboardTimeRules.Evaluate(Trip("UTC", "2027-06-01", "2027-06-08"), null, Utc("2027-06-08T23:59:59Z"));

        Assert.Equal(DashboardTripStanding.InProgress, timing.Standing);
        Assert.Equal(8, timing.DayNumber);
        Assert.Equal(8, timing.TotalDays);
    }

    [Fact]
    public void DayAfterTheLastDay_IsPast()
    {
        var timing = DashboardTimeRules.Evaluate(Trip("UTC", "2027-06-01", "2027-06-08"), null, Utc("2027-06-09T00:00:00Z"));

        Assert.Equal(DashboardTripStanding.Past, timing.Standing);
        Assert.Null(timing.DayNumber);
        Assert.Null(timing.DaysUntilStart);
    }

    // Zone fallback: each step is its own case.
    [Fact]
    public void Zone_StayWinsOverTravelItemAndProfile()
        => AssertZone("America/Chicago", "America/Chicago", "Asia/Tokyo", "America/New_York", "Pacific/Auckland");

    [Fact]
    public void Zone_UnresolvableStay_FallsToTravelEnd()
        => AssertZone("Asia/Tokyo", "Mars/Olympus", "Asia/Tokyo", "America/New_York", "Pacific/Auckland");

    [Fact]
    public void Zone_NoStay_UsesTravelEnd()
        => AssertZone("Asia/Tokyo", null, "Asia/Tokyo", "America/New_York", "Pacific/Auckland");

    [Fact]
    public void Zone_UnresolvableTravel_FallsToItem()
        => AssertZone("America/New_York", null, "Not/AZone", "America/New_York", "Pacific/Auckland");

    [Fact]
    public void Zone_NoLegs_UsesItemZone()
        => AssertZone("America/New_York", null, null, "America/New_York", "Pacific/Auckland");

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Not/AZone")]
    public void Zone_UnresolvableOrMissingItem_FallsToProfile(string? item)
        => AssertZone("Pacific/Auckland", null, null, item, "Pacific/Auckland");

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("Mars/Olympus")]
    public void Zone_BlankOrUnresolvableProfile_FallsToUtc(string? profile)
        => AssertZone("UTC", null, null, null, profile);

    [Fact]
    public void Zone_WhitespaceAroundId_IsTrimmed()
    {
        var (id, zone) = DashboardTimeRules.ResolveReferenceZone("  Asia/Tokyo  ", null, null, null);

        Assert.Equal("Asia/Tokyo", id);
        Assert.Equal(TimeSpan.FromHours(9), zone.BaseUtcOffset);
    }

    [Fact]
    public void Zone_AllMissing_IsUtc_AndNeverThrows()
    {
        var (id, zone) = DashboardTimeRules.ResolveReferenceZone(null, null, null, null);

        Assert.Equal("UTC", id);
        Assert.Equal(TimeSpan.Zero, zone.GetUtcOffset(DateTimeOffset.UtcNow));
    }

    private static void AssertZone(string expected, string? stay, string? travel, string? item, string? profile)
    {
        var (id, _) = DashboardTimeRules.ResolveReferenceZone(stay, travel, item, profile);

        Assert.Equal(expected, id);
    }
}
