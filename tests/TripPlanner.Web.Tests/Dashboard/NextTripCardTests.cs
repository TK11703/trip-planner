using Bunit;
using TripPlanner.Contracts.Dashboard;
using TripPlanner.Contracts.Trips;
using TripPlanner.Web.Components.Dashboard;
using Xunit;

namespace TripPlanner.Web.Tests.Dashboard;

public sealed class NextTripCardTests : BunitContext
{
    private IRenderedComponent<NextTripCard> Card(DashboardNowTrip trip)
        => Render<NextTripCard>(p => p.Add(c => c.Trip, trip));

    private static string TripHref => $"/trips/{DashboardTestData.NowTripId:D}";

    // US1: the Now card.

    [Fact]
    public void InProgress_ShowsTheDayStatus_AndAProgressBarWithTheExactAttributes()
    {
        var cut = Card(DashboardTestData.InProgress(day: 3, total: 8));

        Assert.Equal("in-progress", cut.Find("section.dash-now").GetAttribute("data-phase"));
        Assert.Equal("Happening now", cut.Find("h2#dash-now-heading").TextContent);
        Assert.Equal("Day 3 of 8", cut.Find(".dash-status").TextContent);
        var bar = cut.Find(".dash-progress");
        Assert.Equal("progressbar", bar.GetAttribute("role"));
        Assert.Equal("0", bar.GetAttribute("aria-valuemin"));
        Assert.Equal("8", bar.GetAttribute("aria-valuemax"));
        Assert.Equal("3", bar.GetAttribute("aria-valuenow"));
        Assert.Equal("Day 3 of 8", bar.GetAttribute("aria-valuetext"));
        Assert.Equal("Trip progress", bar.GetAttribute("aria-label"));
        Assert.Equal("--dash-progress: 37.5%", bar.GetAttribute("style"));
        Assert.Single(cut.FindAll(".dash-progress-fill"));
    }

    [Fact]
    public void TheLastDay_ReadsEndsToday_WithTheFillFull()
    {
        var cut = Card(DashboardTestData.InProgress(day: 8, total: 8));

        Assert.Equal("Day 8 of 8 · Ends today", cut.Find(".dash-status").TextContent);
        Assert.Equal("--dash-progress: 100%", cut.Find(".dash-progress").GetAttribute("style"));
        Assert.Equal("Day 8 of 8 · Ends today", cut.Find(".dash-progress").GetAttribute("aria-valuetext"));
    }

    [Theory]
    [InlineData(12, "12 days to go")]
    [InlineData(2, "2 days to go")]
    [InlineData(1, "Starts tomorrow")]
    public void Upcoming_ShowsTheCountdown_WithNoProgressElementAtAll(int until, string expected)
    {
        var cut = Card(DashboardTestData.Upcoming(daysUntil: until));

        Assert.Equal("upcoming", cut.Find("section.dash-now").GetAttribute("data-phase"));
        Assert.Equal("Coming up", cut.Find("h2#dash-now-heading").TextContent);
        Assert.Equal(expected, cut.Find(".dash-status").TextContent);
        Assert.Empty(cut.FindAll(".dash-progress"));
        Assert.Empty(cut.FindAll("[role=progressbar]"));
    }

    [Fact]
    public void NameAndOpenTrip_BothLinkToTheTripPage()
    {
        var cut = Card(DashboardTestData.InProgress(name: "Tokyo spring"));

        Assert.Equal(TripHref, cut.Find("h3.dash-now-name a").GetAttribute("href"));
        Assert.Equal("Tokyo spring", cut.Find("h3.dash-now-name a").TextContent);
        var open = cut.Find("a.dash-open");
        Assert.Equal(TripHref, open.GetAttribute("href"));
        Assert.StartsWith("Open trip", open.TextContent);
        Assert.Contains("Tokyo spring", open.TextContent);
        Assert.Equal("Tokyo spring", open.QuerySelector(".visually-hidden")!.TextContent.Trim());
    }

    [Fact]
    public void NextUp_IsAnOrderedListOfAtMostThree_InTheGivenOrder()
    {
        var items = Enumerable.Range(1, 3).Select(i => DashboardTestData.Item($"Item {i}")).ToArray();

        var cut = Card(DashboardTestData.InProgress(nextUp: items));

        var list = cut.Find("ol.dash-nextup");
        Assert.Equal("Next up", list.GetAttribute("aria-label"));
        Assert.Equal(new[] { "Item 1", "Item 2", "Item 3" }, cut.FindAll(".dash-nextup-title").Select(e => e.TextContent));
    }

    [Fact]
    public void ATravelLeg_ShowsItsModeAsTheType_AndTheModeGlyph()
    {
        var leg = DashboardTestData.Item("JFK to HND", "flight", DashboardNextUpKind.TravelLeg);
        var item = DashboardTestData.Item("Dinner", "reservation");

        var cut = Card(DashboardTestData.InProgress(nextUp: new[] { leg, item }));

        var rows = cut.FindAll(".dash-nextup-item");
        Assert.Equal("Flight", rows[0].QuerySelector(".dash-nextup-type")!.TextContent);
        Assert.Equal("Reservation", rows[1].QuerySelector(".dash-nextup-type")!.TextContent);
        // The mode glyph is the ActionIcon svg; the item glyph is the TrackedItemIcon svg.
        Assert.NotNull(rows[0].QuerySelector("svg"));
        Assert.DoesNotContain("tp-item-icon", rows[0].InnerHtml);
        Assert.Contains("tp-item-icon", rows[1].InnerHtml);
        Assert.Equal("true", rows[0].QuerySelector(".dash-nextup-icon")!.GetAttribute("aria-hidden"));
    }

    // US3, display half: each item in its own zone.

    [Fact]
    public void AnItemInANonProfileZone_ShowsItsOwnZoneName_NeverTheDeviceOrProfileZone()
    {
        var item = DashboardTestData.Item("Temple visit", "activity", zone: "Asia/Tokyo", local: new DateTime(2027, 3, 15, 9, 30, 0));

        var cut = Card(DashboardTestData.InProgress(nextUp: new[] { item }));

        var time = cut.Find("time");
        Assert.Equal("2027-03-15T09:30", time.GetAttribute("datetime"));
        Assert.Matches(@"^Mar 15, 2027, 9:30 AM \w+$", time.TextContent);
        Assert.DoesNotContain("UTC", time.TextContent);
        Assert.DoesNotContain("EDT", time.TextContent);
    }

    [Fact]
    public void AnUnresolvableZone_ShowsTheLocalTimeWithNoZoneName()
    {
        var item = DashboardTestData.Item("Odd zone", zone: "Mars/Olympus", local: new DateTime(2027, 3, 15, 9, 30, 0));

        var cut = Card(DashboardTestData.InProgress(nextUp: new[] { item }));

        Assert.Equal("Mar 15, 2027, 9:30 AM", cut.Find("time").TextContent);
    }

    [Fact]
    public void ALocalTimeInADstGap_RendersAsStored_AndNeverThrows()
    {
        var item = DashboardTestData.Item("Gap", zone: "America/New_York", local: new DateTime(2027, 3, 14, 2, 30, 0));

        var cut = Card(DashboardTestData.InProgress(nextUp: new[] { item }));

        Assert.StartsWith("Mar 14, 2027, 2:30 AM", cut.Find("time").TextContent);
    }

    // Safety and structure.

    [Fact]
    public void NamesAndTitlesWithMarkupCharacters_RenderAsText()
    {
        var item = DashboardTestData.Item("<img src=x onerror=alert(1)> & co");

        var cut = Card(DashboardTestData.InProgress(name: "<b>Bold</b> trip", nextUp: new[] { item }));

        Assert.Empty(cut.FindAll("img"));
        Assert.Empty(cut.FindAll("b"));
        Assert.Equal("<b>Bold</b> trip", cut.Find("h3.dash-now-name a").TextContent);
        Assert.Equal("<img src=x onerror=alert(1)> & co", cut.Find(".dash-nextup-title").TextContent);
    }

    [Fact]
    public void Headings_AreH2ForTheSection_AndH3ForTheName_WithTheSectionNamedByItsHeading()
    {
        var cut = Card(DashboardTestData.InProgress());

        Assert.Equal("dash-now-heading", cut.Find("section.dash-now").GetAttribute("aria-labelledby"));
        Assert.Equal("-1", cut.Find("h2#dash-now-heading").GetAttribute("tabindex"));
        Assert.Single(cut.FindAll("h2"));
        Assert.Single(cut.FindAll("h3"));
        Assert.Empty(cut.FindAll("h1"));
    }

    [Fact]
    public void NoLiveRegions_AreUsed_ForCountdownOrDayNumbers()
    {
        var cut = Card(DashboardTestData.InProgress());

        Assert.Empty(cut.FindAll("[aria-live]"));
        Assert.Empty(cut.FindAll("[role=status]"));
        Assert.Empty(cut.FindAll("[role=alert]"));
    }

    // US4 and US2 (scenario 6): the empty states of the card.

    [Fact]
    public void NothingPlannedYet_OwnerSeesTheAddFirstItemLink_WithTheReturnUrl()
    {
        var cut = Card(DashboardTestData.InProgress(nextUp: Array.Empty<DashboardNextUpItem>(), planned: 0));

        Assert.Equal("Nothing planned yet", cut.Find(".dash-empty").TextContent);
        Assert.Empty(cut.FindAll("ol.dash-nextup"));
        var add = cut.Find("a.dash-add");
        Assert.Equal("Add the first item", add.TextContent);
        Assert.Equal($"/trips/{DashboardTestData.NowTripId:D}/items/new?returnUrl=%2F", add.GetAttribute("href"));
        Assert.Equal(TripHref, cut.Find("a.dash-open").GetAttribute("href"));
    }

    [Fact]
    public void NothingElsePlanned_WhenEveryItemHasFinished_OffersAddAnItem()
    {
        var cut = Card(DashboardTestData.InProgress(nextUp: Array.Empty<DashboardNextUpItem>(), planned: 5));

        Assert.Equal("Nothing else planned", cut.Find(".dash-empty").TextContent);
        Assert.Equal("Add an item", cut.Find("a.dash-add").TextContent);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public void AViewer_SeesNoAddLink_ButStillSeesOpenTrip(int planned)
    {
        var cut = Card(DashboardTestData.InProgress(
            nextUp: Array.Empty<DashboardNextUpItem>(), planned: planned, canAdd: false, access: TripAccessLevel.Viewer));

        Assert.Empty(cut.FindAll("a.dash-add"));
        Assert.Single(cut.FindAll("a.dash-open"));
    }

    [Fact]
    public void WithItemsToShow_NoAddLinkAndNoEmptyLine_Appear()
    {
        var cut = Card(DashboardTestData.InProgress());

        Assert.Empty(cut.FindAll(".dash-empty"));
        Assert.Empty(cut.FindAll("a.dash-add"));
    }
}
