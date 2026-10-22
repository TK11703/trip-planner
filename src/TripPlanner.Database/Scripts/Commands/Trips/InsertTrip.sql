-- US3: Insert a trip owned by the authenticated user. owner_user_id is sourced
-- exclusively from validated authentication context, never from request payloads.
INSERT INTO trips (trip_id, owner_user_id, name, destination, description, start_date, end_date, currency_code, created_at_utc, updated_at_utc)
VALUES (@TripId, @OwnerUserId, @Name, NULL, @Description, @StartDate, @EndDate, COALESCE(@CurrencyCode, 'USD'), @CreatedAtUtc, @CreatedAtUtc)
RETURNING trip_id;
