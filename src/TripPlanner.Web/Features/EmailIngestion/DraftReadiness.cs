using TripPlanner.Contracts.EmailIngestion;

namespace TripPlanner.Web.Features.EmailIngestion;

public enum ReadinessGroup { Ready, NeedsChoice, NeedsDetails }

/// <summary>Where a draft stands and what its next step is, derived from the draft and the traveler's chosen leg.</summary>
/// <param name="Group">The Inbox group the draft belongs to.</param>
/// <param name="Status">One sentence naming the next step.</param>
/// <param name="StatusIcon">The icon-set name that goes with <paramref name="Status"/>.</param>
/// <param name="CanConfirm">Whether the existing confirm sequence can run now.</param>
/// <param name="BulkEligible">Ready, and placed somewhere deliberate; an item that will wait in Unassigned is excluded.</param>
/// <param name="WaitsInUnassigned">The draft is confirmable but no leg covers it.</param>
/// <param name="Destination">"{trip}, {leg}" for the bulk summary when the placement is known.</param>
public sealed record DraftReadiness(
    ReadinessGroup Group,
    string Status,
    string StatusIcon,
    bool CanConfirm,
    bool BulkEligible,
    bool WaitsInUnassigned = false,
    string? Destination = null)
{
    private const string Success = "success";
    private const string Info = "info";
    private const string Warning = "warning";

    /// <summary>Classifies a draft. The confirm rules are the ones the Inbox has always applied.</summary>
    public static DraftReadiness Classify(ParsedItemDraftDto draft, Guid? chosenLegId)
        => draft.ProposedOutcome == DraftOutcome.Leg ? ClassifyLeg(draft) : ClassifyItem(draft, chosenLegId);

    /// <summary>Soonest start first, then the order received; drafts without a start go last.</summary>
    public static IOrderedEnumerable<ParsedItemDraftDto> Sort(IEnumerable<ParsedItemDraftDto> drafts)
        => drafts.OrderBy(draft => draft.StartLocal is null)
            .ThenBy(draft => draft.StartLocal)
            .ThenBy(draft => draft.CreatedAt);

    public static bool IsTravelLeg(ParsedItemDraftDto draft)
        => DraftClassification.IsTravelLeg(draft.LegKind, draft.TransportationMode, draft.Origin, draft.Destination);

    public static PlacementCandidate? Candidate(ParsedItemDraftDto draft, Guid? chosenLegId)
        => chosenLegId is { } legId ? draft.Placement?.Candidates.FirstOrDefault(c => c.TripLegId == legId) : null;

    private static DraftReadiness ClassifyLeg(ParsedItemDraftDto draft)
    {
        if (draft.StartLocal is null || string.IsNullOrWhiteSpace(draft.StartTimeZoneId))
            return Details("Add a start date and time zone");
        if (draft.EndLocal is null || string.IsNullOrWhiteSpace(draft.EndTimeZoneId))
            return Details("Add an end date and time zone");
        if (IsTravelLeg(draft))
        {
            if (string.IsNullOrWhiteSpace(draft.Origin) || string.IsNullOrWhiteSpace(draft.Destination))
                return Details("Add the route");
            if (string.IsNullOrWhiteSpace(draft.TransportationMode))
                return Details("Add the travel mode");
        }

        var tripName = draft.Placement?.SuggestedTripName;
        if (draft.TripId is null && draft.Placement?.SuggestedTripId is null)
            return new DraftReadiness(ReadinessGroup.NeedsChoice, "Choose a trip", Info, false, false);

        return new DraftReadiness(
            ReadinessGroup.Ready,
            string.IsNullOrWhiteSpace(tripName) ? "Will be added to your trip" : $"Will be added to {tripName}",
            Success, true, true, Destination: tripName);
    }

    private static DraftReadiness ClassifyItem(ParsedItemDraftDto draft, Guid? chosenLegId)
    {
        if (draft.StartLocal is null) return Details("Add a start date and time zone");

        var chosen = Candidate(draft, chosenLegId);
        if (chosen is not null) return Placed(chosen);
        if (draft.Placement is { Status: DraftPlacementStatus.Matched, Candidates.Count: > 0 } matched) return Placed(matched.Candidates[0]);

        // A trip the traveler already assigned is enough to confirm, as it always was.
        if (draft.TripId is not null)
        {
            return draft.Placement?.Status == DraftPlacementStatus.NoLegCovers
                ? new DraftReadiness(ReadinessGroup.Ready, "No leg covers these dates. It will wait in Unassigned.", Info, true, false, WaitsInUnassigned: true)
                : new DraftReadiness(ReadinessGroup.Ready, "Goes on the trip you chose", Success, true, true, Destination: draft.Placement?.SuggestedTripName);
        }

        return draft.Placement?.Status switch
        {
            DraftPlacementStatus.InsufficientData => Details("Add a start date and time zone"),
            DraftPlacementStatus.OutsideTripDates => Details("Dates fall outside your trips"),
            DraftPlacementStatus.Ambiguous => new DraftReadiness(ReadinessGroup.NeedsChoice, "Choose where this belongs", Info, false, false),
            DraftPlacementStatus.NoLegCovers => new DraftReadiness(ReadinessGroup.NeedsChoice, "No leg covers these dates. Add a leg, or choose a trip.", Info, false, false),
            _ => new DraftReadiness(ReadinessGroup.NeedsChoice, "Choose a trip", Info, false, false)
        };
    }

    private static DraftReadiness Placed(PlacementCandidate candidate)
    {
        var destination = $"{candidate.TripName}, {candidate.LegTitle}";
        return new DraftReadiness(ReadinessGroup.Ready, $"Goes on {destination}", Success, true, true, Destination: destination);
    }

    private static DraftReadiness Details(string status)
        => new(ReadinessGroup.NeedsDetails, status, Warning, false, false);
}
