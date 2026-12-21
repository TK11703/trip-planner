using Bunit;
using TripPlanner.Contracts.Trips;
using TripPlanner.Web.Components.Dashboard;
using TripPlanner.Web.Components.Trips;
using Xunit;

namespace TripPlanner.Web.Tests.Dashboard;

public sealed class TripsRailTests : BunitContext
{
    private IRenderedComponent<TripsRail> Rail(params TripSummary[] trips)
        => Render<TripsRail>(p => p.Add(c => c.Trips, trips));

    [Fact]
    public void WithNoOtherTrips_NothingRenders_NotEvenAllTrips()
    {
        var cut = Rail();

        Assert.Empty(cut.FindAll("section"));
        Assert.Empty(cut.FindAll("a"));
    }

    [Fact]
    public void RendersAHeading_AFocusableLabelledRegion_AndARealList()
    {
        var cut = Rail(DashboardTestData.Trip("Lisbon"), DashboardTestData.Trip("Porto"));

        Assert.Equal("dash-trips-heading", cut.Find("section.dash-trips").GetAttribute("aria-labelledby"));
        Assert.Equal("Your trips", cut.Find("h2#dash-trips-heading").TextContent);
        var region = cut.Find("div.dash-rail");
        Assert.Equal("region", region.GetAttribute("role"));
        Assert.Equal("Your trips, scrolling list", region.GetAttribute("aria-label"));
        Assert.Equal("0", region.GetAttribute("tabindex"));
        Assert.Equal(2, cut.FindAll("ul.dash-rail-list > li.dash-rail-item").Count);
    }

    [Fact]
    public void AllTrips_IsOutsideTheScrollingRegion_AndLinksToTheTripsPage()
    {
        var cut = Rail(DashboardTestData.Trip());

        var link = cut.Find("a.dash-all-trips");
        Assert.Equal("/trips", link.GetAttribute("href"));
        Assert.Equal("All trips", link.TextContent);
        Assert.Null(link.Closest(".dash-rail"));
        Assert.NotNull(link.Closest(".dash-trips-head"));
    }

    [Fact]
    public void EachCardLink_IsNamedByItsVisibleContent_SoTheVisibleTextIsPartOfTheName()
    {
        var trip = DashboardTestData.Trip("Lisbon in spring");

        var cut = Rail(trip);

        var link = cut.Find("li.dash-rail-item a.trip-card");
        Assert.Equal($"/trips/{trip.TripId:D}", link.GetAttribute("href"));
        // Label in name (WCAG 2.5.3): no aria-labelledby, so the name is the content, which includes the trip name.
        Assert.Null(link.GetAttribute("aria-labelledby"));
        Assert.Contains("Lisbon in spring", link.TextContent);
        Assert.Equal("H3", cut.Find("h3.trip-card-name").TagName);
    }

    [Fact]
    public void AccessBadges_AppearOnRailCards()
    {
        var cut = Rail(
            DashboardTestData.Trip("Mine", TripAccessLevel.Owner),
            DashboardTestData.Trip("Shared edit", TripAccessLevel.Collaborator),
            DashboardTestData.Trip("Shared view", TripAccessLevel.Viewer));

        var cards = cut.FindAll("li.dash-rail-item");
        Assert.Contains("Owned", cards[0].TextContent);
        Assert.Contains("Shared", cards[1].TextContent);
        Assert.Contains("Collaborator", cards[1].TextContent);
        Assert.Contains("Shared", cards[2].TextContent);
        Assert.Contains("Viewer", cards[2].TextContent);
    }

    [Fact]
    public void TripNamesWithMarkupCharacters_RenderAsText()
    {
        var cut = Rail(DashboardTestData.Trip("<script>alert(1)</script> trip"));

        Assert.Empty(cut.FindAll("script"));
        Assert.Equal("<script>alert(1)</script> trip", cut.Find("h3").TextContent);
    }

    [Fact]
    public void TheNameHeading_UsesTheCardsNameRuleAndTheDescriptionTheTwoLineClamp()
    {
        var cut = Rail(DashboardTestData.Trip("A very long trip name", description: "A long description"));

        Assert.NotNull(cut.Find("h3.trip-card-name"));
        Assert.NotNull(cut.Find("p.trip-card-description"));
    }

    // TripCard keeps its markup exactly when no HeadingId is passed (the Trips list does not pass one).

    [Fact]
    public void TripCard_WithoutAHeadingId_HasNeitherAnIdNorAnAriaLabelledBy()
    {
        var trip = DashboardTestData.Trip("Plain");

        var cut = Render<TripCard>(p => p.Add(c => c.Trip, trip));

        Assert.Null(cut.Find("a.trip-card").GetAttribute("aria-labelledby"));
        Assert.Null(cut.Find("h3.trip-card-name").GetAttribute("id"));
        Assert.DoesNotContain("aria-labelledby", cut.Markup);
        Assert.DoesNotContain(" id=", cut.Markup);
    }

    [Fact]
    public void TripCard_WithAHeadingId_SetsBothTheIdAndTheLabelledBy()
    {
        var trip = DashboardTestData.Trip("Named");

        var cut = Render<TripCard>(p => p.Add(c => c.Trip, trip).Add(c => c.HeadingId, "my-heading"));

        Assert.Equal("my-heading", cut.Find("a.trip-card").GetAttribute("aria-labelledby"));
        Assert.Equal("my-heading", cut.Find("h3.trip-card-name").GetAttribute("id"));
    }
}
