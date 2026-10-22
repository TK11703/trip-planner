SELECT
    t.name AS "Name",
    t.description AS "Description",
    t.start_date AS "StartDate",
    t.end_date AS "EndDate",
    t.currency_code AS "CurrencyCode"
FROM trips t
WHERE t.trip_id = @TripId
  AND t.owner_user_id = @OwnerUserId
FOR UPDATE OF t;
