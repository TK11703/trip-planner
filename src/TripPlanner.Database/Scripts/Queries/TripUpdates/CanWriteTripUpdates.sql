SELECT EXISTS (
    SELECT 1
    FROM trips t
    WHERE t.trip_id = @TripId
      AND t.owner_user_id = @OwnerUserId
      AND (
          t.owner_user_id = @CallerUserId
          OR EXISTS (
              SELECT 1
              FROM trip_shares s
              WHERE s.trip_id = t.trip_id
                AND s.access_level = 'collaborator'
                AND (
                    s.member_user_id = @CallerUserId
                    OR (@CallerEmail IS NOT NULL AND s.member_email IS NOT NULL
                        AND lower(s.member_email) = lower(@CallerEmail))
                )
          )
      )
);
