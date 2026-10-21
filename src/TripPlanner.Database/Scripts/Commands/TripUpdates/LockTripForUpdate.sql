SELECT name AS "Name"
FROM trips
WHERE trip_id = @TripId
  AND owner_user_id = @OwnerUserId
FOR UPDATE;
