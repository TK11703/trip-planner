using TripPlanner.Contracts.Common;
using TripPlanner.Contracts.Dashboard;
using TripPlanner.Contracts.Trips;
using TripPlanner.Web.Features.Dashboard;

namespace TripPlanner.Web.Tests.Dashboard;

public sealed class DashboardFormattingTests
{
    private static DashboardNowTrip Trip(DashboardTripPhase phase, int? day, int total, int? until) => new(
        Guid.NewGuid(), "Trip", new DateOnly(2027, 6, 1), new DateOnly(2027, 6, 8), "UTC", phase, day, total, until,
        TripAccessLevel.Owner, true, true, 3, Array.Empty<DashboardNextUpItem>());

    // Status text: the FR-012 table.

    [Theory]
    [InlineData(12, "12 days to go")]
    [InlineData(2, "2 days to go")]
    [InlineData(1, "Starts tomorrow")]
    [InlineData(412, "412 days to go")]
    public void StatusText_Upcoming(int until, string expected)
        => Assert.Equal(expected, DashboardFormatting.StatusText(Trip(DashboardTripPhase.Upcoming, null, 5, until)));

    [Theory]
    [InlineData(1, 8, "Day 1 of 8")]
    [InlineData(3, 8, "Day 3 of 8")]
    [InlineData(7, 8, "Day 7 of 8")]
    [InlineData(8, 8, "Day 8 of 8 · Ends today")]
    [InlineData(1, 1, "Day 1 of 1 · Ends today")]
    public void StatusText_InProgress(int day, int total, string expected)
        => Assert.Equal(expected, DashboardFormatting.StatusText(Trip(DashboardTripPhase.InProgress, day, total, null)));

    [Theory]
    [InlineData(1, 8, "12.5%")]
    [InlineData(3, 8, "37.5%")]
    [InlineData(8, 8, "100%")]
    [InlineData(1, 3, "33.33%")]
    [InlineData(9, 8, "100%")]
    [InlineData(0, 8, "0%")]
    public void ProgressPercent_IsDayOverTotal_WithInvariantDecimals(int day, int total, string expected)
        => Assert.Equal(expected, DashboardFormatting.ProgressPercent(day, total));

    // Counts and plurals.

    [Theory]
    [InlineData(0, "0")]
    [InlineData(1, "1")]
    [InlineData(99, "99")]
    [InlineData(100, "99+")]
    [InlineData(5000, "99+")]
    public void CappedCount_ShowsExactUpTo99_ThenNinetyNinePlus(int count, string expected)
        => Assert.Equal(expected, DashboardFormatting.CappedCount(count));

    [Theory]
    [InlineData(1, "1 draft to review")]
    [InlineData(2, "2 drafts to review")]
    [InlineData(99, "99 drafts to review")]
    [InlineData(100, "99+ drafts to review")]
    public void DraftsText_SingularAndPlural(int count, string expected)
        => Assert.Equal(expected, DashboardFormatting.DraftsText(count));

    [Theory]
    [InlineData(1, 1, "1 item needs a leg")]
    [InlineData(2, 1, "2 items need a leg")]
    [InlineData(2, 2, "2 items need a leg in 2 trips")]
    [InlineData(1, 2, "1 item needs a leg in 2 trips")]
    [InlineData(99, 1, "99 items need a leg")]
    [InlineData(100, 1, "99+ items need a leg")]
    [InlineData(150, 120, "99+ items need a leg in 99+ trips")]
    public void ItemsText_SingularPluralAndTripCount(int items, int trips, string expected)
        => Assert.Equal(expected, DashboardFormatting.ItemsText(items, trips));

    [Theory]
    [InlineData("event", "Event")]
    [InlineData("reservation", "Reservation")]
    [InlineData("activity", "Activity")]
    [InlineData("reminder", "Reminder")]
    [InlineData("flight", "Flight")]
    [InlineData("train", "Train")]
    [InlineData("bus", "Bus")]
    [InlineData("boat", "Boat")]
    [InlineData("car", "Car")]
    [InlineData("zeppelin", "Item")]
    [InlineData(null, "Item")]
    public void TypeLabel_NamesItemsAndModes(string? key, string expected)
        => Assert.Equal(expected, DashboardFormatting.TypeLabel(key));

    // Times in the item's own zone.

    [Fact]
    public void FormatWhen_ResolvableZone_ShowsTheShortZoneName()
    {
        Assert.True(TimezoneOptions.IsSupported("America/New_York"), "This runner has no America/New_York data.");

        Assert.Equal("Mar 14, 2027, 1:25 PM EDT", DashboardFormatting.FormatWhen(new DateTime(2027, 3, 14, 13, 25, 0), "America/New_York"));
        Assert.Equal("Jan 5, 2027, 9:05 AM EST", DashboardFormatting.FormatWhen(new DateTime(2027, 1, 5, 9, 5, 0), "America/New_York"));
    }

    [Fact]
    public void FormatWhen_Utc_ShowsUtc()
        => Assert.Equal("Jun 10, 2027, 12:00 PM UTC", DashboardFormatting.FormatWhen(new DateTime(2027, 6, 10, 12, 0, 0), "UTC"));

    [Theory]
    [InlineData("Mars/Olympus")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void FormatWhen_UnresolvableOrBlankZone_ShowsThePlainLocalTime_WithNoZoneName(string? zone)
        => Assert.Equal("Mar 14, 2027, 1:25 PM", DashboardFormatting.FormatWhen(new DateTime(2027, 3, 14, 13, 25, 0), zone));

    [Fact]
    public void FormatWhen_ALocalTimeInADstGap_DoesNotThrow()
    {
        // 02:30 does not exist in New York on 2027-03-14.
        var text = DashboardFormatting.FormatWhen(new DateTime(2027, 3, 14, 2, 30, 0), "America/New_York");

        Assert.StartsWith("Mar 14, 2027, 2:30 AM", text);
    }

    // Links.

    [Fact]
    public void Links_PointAtTheRightPages()
    {
        var id = Guid.Parse("7a0b8d6e-0000-4000-8000-000000000001");

        Assert.Equal($"/trips/{id:D}", DashboardFormatting.TripUrl(id));
        Assert.Equal($"/trips/{id:D}#unassigned-items", DashboardFormatting.UnassignedItemsUrl(id));
        Assert.Equal($"/trips/{id:D}/items/new?returnUrl=%2F", DashboardFormatting.AddItemUrl(id));
        Assert.Equal("/trips/new?returnUrl=%2F", DashboardFormatting.PlanTripUrl());
        Assert.Equal("/inbox/drafts", DashboardFormatting.DraftsPath);
        Assert.Equal("/trips", DashboardFormatting.AllTripsPath);
    }
}
