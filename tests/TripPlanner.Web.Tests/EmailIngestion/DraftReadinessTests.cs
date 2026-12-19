using TripPlanner.Contracts.EmailIngestion;
using TripPlanner.Contracts.TripItems;
using TripPlanner.Web.Features.EmailIngestion;
using Xunit;

namespace TripPlanner.Web.Tests.EmailIngestion;

public class DraftReadinessTests
{
    private static readonly Guid TripId = Guid.NewGuid();
    private static readonly DateTime Start = new(2026, 8, 14, 15, 0, 0);

    private static PlacementCandidate Candidate(string leg = "San Francisco") =>
        new(TripId, "West Coast", Guid.NewGuid(), leg, new DateTimeOffset(2026, 8, 12, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(2026, 8, 16, 0, 0, 0, TimeSpan.Zero));

    private static ParsedItemDraftDto Item(DateTime? start = null, Guid? tripId = null, DraftPlacement? placement = null, DateTimeOffset? created = null) =>
        new(Guid.NewGuid(), Guid.NewGuid(), tripId, null, "flight", "Flight ABC123", null, start ?? Start, "America/Los_Angeles", null, null, null, null, 0.9,
            ReviewStatus.PendingReview, created ?? DateTimeOffset.UtcNow, placement);

    private static ParsedItemDraftDto Leg(
        Guid? tripId = null, string? tripName = null, string? startZone = "UTC", DateTime? end = null, string? endZone = "UTC",
        string? kind = TripLegKinds.Travel, string? mode = TransportationModes.Flight, string? origin = "SEA", string? destination = "JFK")
        => Item(tripId: tripId, placement: tripName is null ? null : new DraftPlacement(DraftPlacementStatus.NoLegCovers, TripId, null, [], tripName)) with
        {
            ProposedOutcome = DraftOutcome.Leg,
            StartTimeZoneId = startZone,
            EndLocal = end ?? Start.AddHours(5),
            EndTimeZoneId = endZone,
            LegKind = kind,
            TransportationMode = mode,
            Origin = origin,
            Destination = destination
        };

    private static DraftPlacement Placement(DraftPlacementStatus status, params PlacementCandidate[] candidates) =>
        new(status, candidates.FirstOrDefault()?.TripId, candidates.FirstOrDefault()?.TripLegId, candidates);

    // ---- Items ----

    [Fact]
    public void AMatchedItem_IsReady_AndNamesItsDestination()
    {
        var candidate = Candidate();

        var result = DraftReadiness.Classify(Item(placement: Placement(DraftPlacementStatus.Matched, candidate)), candidate.TripLegId);

        Assert.Equal(ReadinessGroup.Ready, result.Group);
        Assert.Equal("Goes on West Coast, San Francisco", result.Status);
        Assert.Equal("West Coast, San Francisco", result.Destination);
        Assert.True(result.CanConfirm);
        Assert.True(result.BulkEligible);
    }

    [Fact]
    public void AMatchedItem_IsReadyEvenBeforeAChoiceIsRecorded()
    {
        var result = DraftReadiness.Classify(Item(placement: Placement(DraftPlacementStatus.Matched, Candidate())), null);

        Assert.Equal(ReadinessGroup.Ready, result.Group);
    }

    [Fact]
    public void AnAmbiguousItem_NeedsAChoice_UntilALegIsChosen()
    {
        var first = Candidate("San Francisco");
        var second = Candidate("Napa");
        var draft = Item(placement: Placement(DraftPlacementStatus.Ambiguous, first, second));

        var open = DraftReadiness.Classify(draft, null);
        var chosen = DraftReadiness.Classify(draft, second.TripLegId);

        Assert.Equal(ReadinessGroup.NeedsChoice, open.Group);
        Assert.Equal("Choose where this belongs", open.Status);
        Assert.False(open.CanConfirm);
        Assert.Equal(ReadinessGroup.Ready, chosen.Group);
        Assert.Equal("Goes on West Coast, Napa", chosen.Status);
    }

    [Fact]
    public void AChosenLegThatIsNotACandidate_DoesNotCountAsAChoice()
    {
        var draft = Item(placement: Placement(DraftPlacementStatus.Ambiguous, Candidate(), Candidate("Napa")));

        Assert.Equal(ReadinessGroup.NeedsChoice, DraftReadiness.Classify(draft, Guid.NewGuid()).Group);
    }

    [Fact]
    public void ATripWithNoCoveringLeg_IsReadyButWaitsInUnassigned_AndIsLeftOutOfBulk()
    {
        var draft = Item(tripId: TripId, placement: Placement(DraftPlacementStatus.NoLegCovers));

        var result = DraftReadiness.Classify(draft, null);

        Assert.Equal(ReadinessGroup.Ready, result.Group);
        Assert.Equal("No leg covers these dates. It will wait in Unassigned.", result.Status);
        Assert.True(result.WaitsInUnassigned);
        Assert.True(result.CanConfirm);
        Assert.False(result.BulkEligible);
    }

    [Fact]
    public void NoCoveringLegAndNoTrip_NeedsAChoice()
    {
        var result = DraftReadiness.Classify(Item(placement: Placement(DraftPlacementStatus.NoLegCovers)), null);

        Assert.Equal(ReadinessGroup.NeedsChoice, result.Group);
        Assert.False(result.CanConfirm);
    }

    [Fact]
    public void DatesOutsideEveryTrip_NeedDetails_UnlessATripWasAssigned()
    {
        var unassigned = DraftReadiness.Classify(Item(placement: Placement(DraftPlacementStatus.OutsideTripDates)), null);
        var assigned = DraftReadiness.Classify(Item(tripId: TripId, placement: Placement(DraftPlacementStatus.OutsideTripDates)), null);

        Assert.Equal(ReadinessGroup.NeedsDetails, unassigned.Group);
        Assert.Equal("Dates fall outside your trips", unassigned.Status);
        Assert.Equal(ReadinessGroup.Ready, assigned.Group);
        Assert.True(assigned.CanConfirm);
    }

    [Fact]
    public void AnItemWithoutAStart_NeedsDetails_WhateverElseIsKnown()
    {
        var draft = Item(tripId: TripId) with { StartLocal = null };

        var result = DraftReadiness.Classify(draft, null);

        Assert.Equal(ReadinessGroup.NeedsDetails, result.Group);
        Assert.Equal("Add a start date and time zone", result.Status);
        Assert.False(result.CanConfirm);
    }

    [Fact]
    public void InsufficientData_NeedsDetails()
    {
        var result = DraftReadiness.Classify(Item(placement: Placement(DraftPlacementStatus.InsufficientData)), null);

        Assert.Equal(ReadinessGroup.NeedsDetails, result.Group);
    }

    [Theory]
    [InlineData(false, ReadinessGroup.NeedsChoice, false)]
    [InlineData(true, ReadinessGroup.Ready, true)]
    public void AnItemWithNoSuggestion_NeedsATrip_UntilOneIsAssigned(bool hasTrip, ReadinessGroup expected, bool canConfirm)
    {
        var result = DraftReadiness.Classify(Item(tripId: hasTrip ? TripId : null), null);

        Assert.Equal(expected, result.Group);
        Assert.Equal(canConfirm, result.CanConfirm);
    }

    // ---- Legs ----

    [Fact]
    public void ALegWithASuggestedTrip_IsReady_AndNamesIt()
    {
        var result = DraftReadiness.Classify(Leg(tripName: "West Coast"), null);

        Assert.Equal(ReadinessGroup.Ready, result.Group);
        Assert.Equal("Will be added to West Coast", result.Status);
        Assert.True(result.BulkEligible);
    }

    [Fact]
    public void ALegOnAChosenTripWithNoName_StillSaysWhereItGoes()
    {
        var result = DraftReadiness.Classify(Leg(tripId: TripId), null);

        Assert.Equal("Will be added to your trip", result.Status);
    }

    [Fact]
    public void ALegWithNoTrip_NeedsAChoice()
    {
        var result = DraftReadiness.Classify(Leg(), null);

        Assert.Equal(ReadinessGroup.NeedsChoice, result.Group);
        Assert.Equal("Choose a trip", result.Status);
        Assert.False(result.CanConfirm);
    }

    [Theory]
    [InlineData(null, "Add a start date and time zone")]
    public void ALegWithoutAStartZone_NeedsDetails(string? zone, string status)
    {
        var result = DraftReadiness.Classify(Leg(tripId: TripId, startZone: zone), null);

        Assert.Equal(ReadinessGroup.NeedsDetails, result.Group);
        Assert.Equal(status, result.Status);
    }

    [Fact]
    public void ALegWithoutAnEndZone_NeedsDetails()
    {
        var result = DraftReadiness.Classify(Leg(tripId: TripId, endZone: " "), null);

        Assert.Equal("Add an end date and time zone", result.Status);
    }

    [Theory]
    [InlineData(null, "JFK", TransportationModes.Flight, "Add the route")]
    [InlineData("SEA", null, TransportationModes.Flight, "Add the route")]
    [InlineData("SEA", "JFK", null, "Add the travel mode")]
    public void ATravelLeg_NeedsItsRouteAndMode(string? origin, string? destination, string? mode, string status)
    {
        var result = DraftReadiness.Classify(Leg(tripId: TripId, origin: origin, destination: destination, mode: mode), null);

        Assert.Equal(ReadinessGroup.NeedsDetails, result.Group);
        Assert.Equal(status, result.Status);
    }

    [Fact]
    public void AStay_NeedsNoRoute()
    {
        var result = DraftReadiness.Classify(Leg(tripId: TripId, kind: TripLegKinds.Stay, mode: null, origin: null, destination: null), null);

        Assert.Equal(ReadinessGroup.Ready, result.Group);
    }

    // ---- Order ----

    [Fact]
    public void Sorting_PutsTheSoonestStartFirst_ThenTheOrderReceived_AndUndatedLast()
    {
        var late = Item(new DateTime(2026, 9, 1, 9, 0, 0));
        var early = Item(new DateTime(2026, 8, 1, 9, 0, 0));
        var tieFirst = Item(new DateTime(2026, 8, 20, 9, 0, 0), created: new DateTimeOffset(2026, 7, 1, 0, 0, 0, TimeSpan.Zero));
        var tieSecond = Item(new DateTime(2026, 8, 20, 9, 0, 0), created: new DateTimeOffset(2026, 7, 2, 0, 0, 0, TimeSpan.Zero));
        var undated = Item() with { StartLocal = null };

        var sorted = DraftReadiness.Sort([undated, late, tieSecond, early, tieFirst]).ToList();

        Assert.Equal([early, tieFirst, tieSecond, late, undated], sorted);
    }
}
