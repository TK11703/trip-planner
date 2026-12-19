using TripPlanner.Contracts.EmailIngestion;

namespace TripPlanner.Web.Features.EmailIngestion;

/// <summary>What happened when a draft was confirmed. On success the trip is named for the notice that follows.</summary>
/// <param name="Succeeded">Whether the draft became an item or a leg.</param>
/// <param name="Error">The refusal, with the offending input named when the API named one.</param>
/// <param name="TripId">The trip the draft went to, when known.</param>
/// <param name="TripName">That trip's name, when the draft carried it.</param>
public sealed record DraftConfirmation(bool Succeeded, string? Error, Guid? TripId, string? TripName)
{
    public static DraftConfirmation Refused(string error) => new(false, error, null, null);
}

public interface IDraftConfirmationService
{
    /// <summary>Writes the chosen placement when it differs from what is saved, then confirms the draft.</summary>
    Task<DraftConfirmation> ConfirmAsync(ParsedItemDraftDto draft, Guid? chosenLegId, CancellationToken ct = default);
}

/// <summary>The Inbox's confirm sequence, shared by confirming one draft and confirming many.</summary>
public sealed class DraftConfirmationService(IEmailIngestionApiClient api) : IDraftConfirmationService
{
    public async Task<DraftConfirmation> ConfirmAsync(ParsedItemDraftDto draft, Guid? chosenLegId, CancellationToken ct = default)
    {
        // The confirm endpoint acts on the draft's saved state, so the traveler's chosen
        // placement is written first — this click is the explicit action FR-006 requires.
        //
        // Every field has to be carried through, not just the placement: this request
        // replaces the stored row, so omitting the outcome and the route would silently
        // reset the draft to an item and discard the journey the traveler confirmed
        // (FR-024, FR-025). A leg is never placed inside a leg, so this only ever runs for
        // an item outcome, but the values are passed through regardless.
        var chosen = DraftReadiness.Candidate(draft, chosenLegId);
        var suggestedTripId = draft.TripId ?? draft.Placement?.SuggestedTripId;
        var targetTripId = chosen?.TripId ?? suggestedTripId;
        var targetLegId = draft.ProposedOutcome == DraftOutcome.Item ? chosen?.TripLegId ?? draft.TripLegId : draft.TripLegId;
        if (targetTripId is not null
            && (draft.TripId != targetTripId || draft.TripLegId != targetLegId))
        {
            var saved = await api.UpdateDraftAsync(draft.ParsedItemDraftId, new UpdateParsedItemDraftRequest(
                targetTripId, targetLegId, draft.ItemType, draft.Title, draft.Location,
                draft.StartLocal, draft.StartTimeZoneId, draft.EndLocal, draft.EndTimeZoneId,
                draft.ConfirmationCode, draft.Notes,
                draft.ProposedOutcome, draft.Origin, draft.Destination,
                draft.TransportationMode, draft.TravelCost, draft.EstimatedCost, draft.LegKind), ct);

            if (!saved.Succeeded) return DraftConfirmation.Refused(Describe(saved.Field, saved.Error?.Message));
        }

        var result = await api.ConfirmDraftAsync(draft.ParsedItemDraftId, ct);

        // Nothing was written on a refusal, so the draft stays in the queue for the traveler to fix.
        return result.Succeeded
            ? new DraftConfirmation(true, null, targetTripId, chosen?.TripName ?? draft.Placement?.SuggestedTripName)
            : DraftConfirmation.Refused(Describe(result.Field, result.Error?.Message));
    }

    /// <summary>Names the refused input alongside the reason, when the API named one.</summary>
    public static string Describe(string? field, string? message)
    {
        var reason = string.IsNullOrWhiteSpace(message) ? "We couldn't add this item. Please try again." : message;
        return field is null ? reason : $"{FieldLabel(field)}: {reason}";
    }

    private static string FieldLabel(string field) => field switch
    {
        "estimatedCost" => "Cost",
        "tripId" => "Trip",
        "tripLegId" => "Trip leg",
        "title" => "Title",
        "startLocal" => "Start",
        "endLocal" => "End",
        "startTimeZoneId" => "Start timezone",
        "itemType" => "Type",
        _ => field
    };
}
