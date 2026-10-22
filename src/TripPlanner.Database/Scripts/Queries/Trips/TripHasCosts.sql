SELECT
    EXISTS (
        SELECT 1
        FROM tracked_items
        WHERE trip_id = @TripId
          AND estimated_cost IS NOT NULL
    )
    OR EXISTS (
        SELECT 1
        FROM trip_legs
        WHERE trip_id = @TripId
          AND travel_cost IS NOT NULL
    );
