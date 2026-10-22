SELECT
    trip_id AS "TripId",
    proposed_outcome AS "ProposedOutcome",
    review_status AS "ReviewStatus",
    tracked_item_id AS "TrackedItemId",
    created_trip_leg_id AS "CreatedTripLegId",
    estimated_cost AS "EstimatedCost",
    estimated_cost_currency_code AS "EstimatedCostCurrencyCode"
FROM parsed_item_drafts
WHERE parsed_item_draft_id = @ParsedItemDraftId
  AND user_id = @UserId
FOR UPDATE;
