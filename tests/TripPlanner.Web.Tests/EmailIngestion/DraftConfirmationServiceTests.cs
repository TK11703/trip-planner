using TripPlanner.Contracts.EmailIngestion;
using TripPlanner.Contracts.Errors;
using TripPlanner.Web.Features.EmailIngestion;
using TripPlanner.Web.Tests.Infrastructure;
using Xunit;

namespace TripPlanner.Web.Tests.EmailIngestion;

/// <summary>Pins the confirm sequence the Inbox has always used, now shared by single and bulk confirmation.</summary>
public class DraftConfirmationServiceTests
{
    private static readonly Guid TripId = Guid.NewGuid();

    private static PlacementCandidate Candidate(string leg = "San Francisco") =>
        new(TripId, "West Coast", Guid.NewGuid(), leg, new DateTimeOffset(2026, 8, 12, 0, 0, 0, TimeSpan.Zero), null);

    private static ParsedItemDraftDto Draft(Guid? tripId = null, Guid? legId = null, DraftPlacement? placement = null) =>
        new ParsedItemDraftDto(Guid.NewGuid(), Guid.NewGuid(), tripId, legId, "flight", "Flight ABC123", "SEA",
            new DateTime(2026, 8, 14, 15, 0, 0), "America/Los_Angeles", null, null, "ABC123", "notes", 0.9,
            ReviewStatus.PendingReview, DateTimeOffset.UtcNow, placement) with { EstimatedCost = 75.25m };

    private static (DraftConfirmationService Service, StubEmailIngestionApiClient Api) Create(ParsedItemDraftDto draft)
    {
        var api = new StubEmailIngestionApiClient([draft]);
        return (new DraftConfirmationService(api), api);
    }

    [Fact]
    public async Task WritesTheChosenPlacementThenConfirms_CarryingEveryField()
    {
        var candidate = Candidate();
        var draft = Draft(placement: new DraftPlacement(DraftPlacementStatus.Ambiguous, null, null, [candidate]));
        var (service, api) = Create(draft);

        var result = await service.ConfirmAsync(draft, candidate.TripLegId);

        Assert.True(result.Succeeded);
        var (draftId, request) = Assert.Single(api.Updated);
        Assert.Equal(draft.ParsedItemDraftId, draftId);
        Assert.Equal(candidate.TripId, request.TripId);
        Assert.Equal(candidate.TripLegId, request.TripLegId);
        Assert.Equal(75.25m, request.EstimatedCost);
        Assert.Equal("ABC123", request.ConfirmationCode);
        Assert.Equal("America/Los_Angeles", request.StartTimeZoneId);
        Assert.Equal(draft.ParsedItemDraftId, Assert.Single(api.Confirmed));
        Assert.Equal(candidate.TripId, result.TripId);
        Assert.Equal("West Coast", result.TripName);
    }

    [Fact]
    public async Task DoesNotWriteWhenTheSavedPlacementAlreadyMatches()
    {
        var candidate = Candidate();
        var draft = Draft(candidate.TripId, candidate.TripLegId, new DraftPlacement(DraftPlacementStatus.Matched, candidate.TripId, candidate.TripLegId, [candidate]));
        var (service, api) = Create(draft);

        var result = await service.ConfirmAsync(draft, candidate.TripLegId);

        Assert.True(result.Succeeded);
        Assert.Empty(api.Updated);
        Assert.Single(api.Confirmed);
    }

    [Fact]
    public async Task DoesNotWriteWhenThereIsNoTripToWriteTo_AndStillAsksTheApi()
    {
        var draft = Draft();
        var (service, api) = Create(draft);

        await service.ConfirmAsync(draft, null);

        Assert.Empty(api.Updated);
        Assert.Single(api.Confirmed);
    }

    [Fact]
    public async Task ATripAssignedByTheTraveler_NeedsNoLegToBeWritten()
    {
        var draft = Draft(TripId);
        var (service, api) = Create(draft);

        var result = await service.ConfirmAsync(draft, null);

        Assert.True(result.Succeeded);
        Assert.Empty(api.Updated);
        Assert.Equal(TripId, result.TripId);
    }

    [Fact]
    public async Task ARefusedWrite_StopsBeforeConfirming_AndNamesTheField()
    {
        var candidate = Candidate();
        var draft = Draft(placement: new DraftPlacement(DraftPlacementStatus.Ambiguous, null, null, [candidate]));
        var (service, api) = Create(draft);
        api.NextError = ApiError.ValidationFailed("Start must fall within the trip leg.", "startLocal");

        var result = await service.ConfirmAsync(draft, candidate.TripLegId);

        Assert.False(result.Succeeded);
        Assert.Equal("Start: Start must fall within the trip leg.", result.Error);
        Assert.Empty(api.Confirmed);
    }

    [Fact]
    public async Task ARefusedConfirmation_IsReturned_AndLeavesTheDraftInPlace()
    {
        var draft = Draft(TripId);
        var (service, api) = Create(draft);
        api.NextError = ApiError.ValidationFailed("Cost is too large.", "estimatedCost");

        var result = await service.ConfirmAsync(draft, null);

        Assert.False(result.Succeeded);
        Assert.Equal("Cost: Cost is too large.", result.Error);
        Assert.Null(result.TripId);
    }

    [Fact]
    public async Task ALegDraft_IsNeverDemotedByTheWrite()
    {
        var draft = Draft(placement: new DraftPlacement(DraftPlacementStatus.NoLegCovers, TripId, null, [], "West Coast")) with
        {
            ProposedOutcome = DraftOutcome.Leg,
            Origin = "SEA",
            Destination = "JFK",
            TransportationMode = "flight",
            LegKind = "travel",
            EndLocal = new DateTime(2026, 8, 14, 20, 0, 0),
            EndTimeZoneId = "America/New_York"
        };
        var (service, api) = Create(draft);

        var result = await service.ConfirmAsync(draft, null);

        Assert.True(result.Succeeded);
        var (_, request) = Assert.Single(api.Updated);
        Assert.Equal(DraftOutcome.Leg, request.ProposedOutcome);
        Assert.Equal("SEA", request.Origin);
        Assert.Equal("JFK", request.Destination);
        Assert.Equal("flight", request.TransportationMode);
        Assert.Equal(TripId, request.TripId);
        Assert.Null(request.TripLegId);
        Assert.Equal("West Coast", result.TripName);
    }

    [Theory]
    [InlineData(null, null, "We couldn't add this item. Please try again.")]
    [InlineData(null, "Nope.", "Nope.")]
    [InlineData("tripLegId", "Pick one.", "Trip leg: Pick one.")]
    [InlineData("somethingNew", "Bad.", "somethingNew: Bad.")]
    public void Describe_NamesTheRefusedInput(string? field, string? message, string expected)
    {
        Assert.Equal(expected, DraftConfirmationService.Describe(field, message));
    }
}
