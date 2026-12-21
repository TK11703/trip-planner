-- Feature 048: the next unfinished tracked items and travel legs (never stay legs) of one trip, for the Now card.
-- The caller's access is re-checked here, so a trip id the caller cannot open returns no rows.
-- Parameters: @UserId and @CallerEmail from the validated claims, @TripId, @NowUtc, @Take.
WITH access AS (
    SELECT t.owner_user_id
    FROM trips t
    WHERE t.trip_id = @TripId
      AND (t.owner_user_id = @UserId
           OR EXISTS (
               SELECT 1
               FROM trip_shares s
               WHERE s.trip_id = t.trip_id
                 AND (s.member_user_id = @UserId
                      OR (@CallerEmail IS NOT NULL AND s.member_email IS NOT NULL
                          AND lower(s.member_email) = lower(@CallerEmail)))))
),
next_up AS (
    SELECT
        l.trip_leg_id            AS item_id,
        'leg'::text              AS kind,
        l.transportation_mode    AS type_key,
        l.title                  AS title,
        l.start_local            AS start_local,
        l.start_time_zone_id     AS start_time_zone_id,
        l.start_at               AS starts_at_utc,
        l.end_at                 AS ends_at_utc,
        0                        AS kind_rank,
        l.sort_order             AS sort_order
    FROM trip_legs l
    JOIN access a ON l.owner_user_id = a.owner_user_id
    WHERE l.trip_id = @TripId
      AND l.leg_kind = 'travel'
      AND COALESCE(l.end_at, l.start_at) >= @NowUtc
    UNION ALL
    SELECT
        i.tracked_item_id,
        'item'::text,
        i.item_type,
        i.title,
        i.start_local,
        i.start_time_zone_id,
        i.starts_at,
        i.ends_at,
        1,
        i.sort_order
    FROM tracked_items i
    JOIN access a ON i.owner_user_id = a.owner_user_id
    WHERE i.trip_id = @TripId
      AND COALESCE(i.ends_at, i.starts_at) >= @NowUtc
)
SELECT
    item_id            AS "ItemId",
    kind               AS "Kind",
    type_key           AS "TypeKey",
    title              AS "Title",
    start_local        AS "StartLocal",
    start_time_zone_id AS "StartTimeZoneId",
    starts_at_utc      AS "StartsAtUtc",
    ends_at_utc        AS "EndsAtUtc"
FROM next_up
ORDER BY starts_at_utc, kind_rank, sort_order, title COLLATE "C", item_id
LIMIT @Take;
