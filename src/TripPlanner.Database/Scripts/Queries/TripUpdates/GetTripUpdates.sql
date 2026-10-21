WITH access AS (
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
                    AND (
                        s.member_user_id = @CallerUserId
                        OR (@CallerEmail IS NOT NULL AND s.member_email IS NOT NULL
                            AND lower(s.member_email) = lower(@CallerEmail))
                    )
              )
          )
    ) AS "IsAuthorized"
),
page AS (
    SELECT
        u.trip_update_id AS "TripUpdateId",
        u.trip_id AS "TripId",
        u.category AS "Category",
        u.operation AS "Operation",
        u.subject_type AS "SubjectType",
        u.subject_id AS "SubjectId",
        u.subject_title AS "SubjectTitle",
        CASE
            WHEN u.subject_type = 'trip' THEN EXISTS (
                SELECT 1 FROM trips t
                WHERE t.trip_id = u.subject_id AND t.trip_id = u.trip_id AND t.owner_user_id = @OwnerUserId)
            WHEN u.subject_type = 'leg' THEN EXISTS (
                SELECT 1 FROM trip_legs l
                WHERE l.trip_leg_id = u.subject_id AND l.trip_id = u.trip_id AND l.owner_user_id = @OwnerUserId)
            WHEN u.subject_type = 'item' THEN EXISTS (
                SELECT 1 FROM tracked_items i
                WHERE i.tracked_item_id = u.subject_id AND i.trip_id = u.trip_id AND i.owner_user_id = @OwnerUserId)
            ELSE false
        END AS "SubjectAvailable",
        u.message AS "Message",
        u.actor_display_name AS "ActorDisplayName",
        u.workflow_source AS "WorkflowSource",
        u.recorded_at_utc AS "RecordedAtUtc"
    FROM trip_updates u
    WHERE u.trip_id = @TripId
      AND EXISTS (
          SELECT 1
          FROM trips t
          WHERE t.trip_id = u.trip_id AND t.owner_user_id = @OwnerUserId
      )
      AND (@BeforeAt IS NULL OR (u.recorded_at_utc, u.trip_update_id) < (@BeforeAt, @BeforeId))
    ORDER BY u.recorded_at_utc DESC, u.trip_update_id DESC
    LIMIT @PageSize
)
SELECT
    access."IsAuthorized",
    page."TripUpdateId",
    page."TripId",
    page."Category",
    page."Operation",
    page."SubjectType",
    page."SubjectId",
    page."SubjectTitle",
    page."SubjectAvailable",
    page."Message",
    page."ActorDisplayName",
    page."WorkflowSource",
    page."RecordedAtUtc"
FROM access
LEFT JOIN page ON access."IsAuthorized";
