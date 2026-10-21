SELECT
    trip_id AS "TripId",
    proposed_outcome AS "ProposedOutcome",
    review_status AS "ReviewStatus",
    tracked_item_id AS "TrackedItemId",
    created_trip_leg_id AS "CreatedTripLegId"
FROM parsed_item_drafts
WHERE parsed_item_draft_id = @ParsedItemDraftId
  AND user_id = @UserId
FOR UPDATE;
