using TripPlanner.Contracts.TripItems;
using TripPlanner.Contracts.Trips;
using TripPlanner.Web.Features.Trips;
using Xunit;

namespace TripPlanner.Web.Tests.Trips;

public class TrackedItemUpdateMapperTests
{
    private static readonly Guid TripId = Guid.NewGuid();

    private static TrackedItemDto Item(DateTime start, Guid? legId = null, string zone = "UTC") => new(
        Guid.NewGuid(), TripId, legId, "reservation", "Hotel Kabuki", "Tokyo", start, zone,
        new DateTimeOffset(start, TimeSpan.Zero), start.AddHours(2), zone, new DateTimeOffset(start.AddHours(2), TimeSpan.Zero),
        "teal", "ABC123", "Late check in", 3, 125.5m);

    private static TripLegDto Leg(string title, DateTime start, DateTime end, string? kind = TripLegKinds.Stay, string? mode = null, int sort = 0, string zone = "UTC") =>
        new(Guid.NewGuid(), TripId, title, null, null, start, zone, null, end, zone, null, null, sort, kind, mode);

    [Fact]
    public void EveryUpdateField_IsCopiedFromTheItem_AndOnlyTheLegChanges()
    {
        var item = Item(new DateTime(2026, 7, 14, 9, 0, 0));
        var legId = Guid.NewGuid();

        var request = TrackedItemUpdateMapper.ToUpdateRequest(item, legId);

        Assert.Equal(legId, request.TripLegId);
        Assert.Equal(item.ItemType, request.ItemType);
        Assert.Equal(item.Title, request.Title);
        Assert.Equal(item.Location, request.Location);
        Assert.Equal(item.StartLocal, request.StartLocal);
        Assert.Equal(item.StartTimeZoneId, request.StartTimeZoneId);
        Assert.Equal(item.EndLocal, request.EndLocal);
        Assert.Equal(item.EndTimeZoneId, request.EndTimeZoneId);
        Assert.Equal(item.DisplayColor, request.DisplayColor);
        Assert.Equal(item.ConfirmationCode, request.ConfirmationCode);
        Assert.Equal(item.Notes, request.Notes);
        Assert.Equal(item.EstimatedCost, request.EstimatedCost);
    }

    [Fact]
    public void TheRequestHasNoFieldTheMapperDoesNotKnowAbout()
    {
        // A new field on the request would silently be dropped by an assignment, so this fails first.
        var fields = typeof(UpdateTrackedItemRequest).GetProperties().Select(p => p.Name).Order().ToArray();

        Assert.Equal(["ConfirmationCode", "DisplayColor", "EndLocal", "EndTimeZoneId", "EstimatedCost", "ItemType", "Location",
            "Notes", "StartLocal", "StartTimeZoneId", "Title", "TripLegId"], fields);
    }

    [Fact]
    public void EligibleLegs_AreStaysAndCarLegsThatCoverTheStart_InStartOrder()
    {
        var item = Item(new DateTime(2026, 7, 15, 12, 0, 0));
        var later = Leg("Later stay", new DateTime(2026, 7, 15, 0, 0, 0), new DateTime(2026, 7, 20, 0, 0, 0));
        var earlier = Leg("Car", new DateTime(2026, 7, 14, 0, 0, 0), new DateTime(2026, 7, 16, 0, 0, 0), TripLegKinds.Travel, TransportationModes.Car);
        var flight = Leg("Flight", new DateTime(2026, 7, 15, 8, 0, 0), new DateTime(2026, 7, 15, 20, 0, 0), TripLegKinds.Travel, TransportationModes.Flight);
        var elsewhere = Leg("Before", new DateTime(2026, 7, 1, 0, 0, 0), new DateTime(2026, 7, 5, 0, 0, 0));

        var legs = TrackedItemUpdateMapper.EligibleLegs(item, [later, flight, elsewhere, earlier]);

        Assert.Equal(["Car", "Later stay"], legs.Select(leg => leg.Title));
    }

    [Fact]
    public void ALegThatEndsBeforeTheItemStarts_IsNotOffered()
    {
        var item = Item(new DateTime(2026, 7, 15, 12, 0, 0));

        Assert.Empty(TrackedItemUpdateMapper.EligibleLegs(item, [Leg("Ends early", new DateTime(2026, 7, 10, 0, 0, 0), new DateTime(2026, 7, 15, 11, 59, 0))]));
    }

    [Fact]
    public void TheWindowIsReadInTheLegsOwnTimeZone()
    {
        // 09:00 UTC is 05:00 in New York, so a New York leg that opens at 08:00 local does not cover it yet.
        var item = Item(new DateTime(2026, 7, 15, 9, 0, 0));
        var leg = Leg("NY", new DateTime(2026, 7, 15, 8, 0, 0), new DateTime(2026, 7, 16, 8, 0, 0), zone: "America/New_York");

        Assert.Empty(TrackedItemUpdateMapper.EligibleLegs(item, [leg]));
    }
}
