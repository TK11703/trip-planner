-- Feature 048: facts for the signed-in dashboard, three result sets in one round trip.
--   (1) one row per trip the caller can open (owned, or shared by user id or by email), with the
--       counts, zone candidates and next-unfinished instant the C# rules need;
--   (2) the caller's pending inbox draft count;
--   (3) the caller's profile time zone (no row when the caller has no profile).
-- Parameters: @UserId and @CallerEmail come only from the validated claims; @NowUtc is the injected clock.
--
-- Legs and items are joined on BOTH owner_user_id and trip_id: they always carry the trip owner's id, and
-- the pair lets PostgreSQL use the (owner_user_id, trip_id, ...) indexes. An item or leg is unfinished when
-- COALESCE(end, start) >= @NowUtc.
WITH access_rows AS (
    SELECT
        t.trip_id,
        t.owner_user_id,
        t.name,
        left(t.description, 500) AS description,
        t.start_date,
        t.end_date,
        t.updated_at_utc,
        'owner'::text AS access_level,
        0 AS access_rank
    FROM trips t
    WHERE t.owner_user_id = @UserId
    UNION ALL
    SELECT
        t.trip_id,
        t.owner_user_id,
        t.name,
        left(t.description, 500) AS description,
        t.start_date,
        t.end_date,
        t.updated_at_utc,
        s.access_level,
        CASE s.access_level WHEN 'collaborator' THEN 1 ELSE 2 END AS access_rank
    FROM trip_shares s
    JOIN trips t ON t.trip_id = s.trip_id
    WHERE s.member_user_id = @UserId
       OR (@CallerEmail IS NOT NULL AND s.member_email IS NOT NULL
           AND lower(s.member_email) = lower(@CallerEmail))
),
accessible AS (
    -- One row per trip: an owner who also holds a share, or two matching shares, never repeat a trip.
    SELECT DISTINCT ON (trip_id)
        trip_id, owner_user_id, name, description, start_date, end_date, updated_at_utc, access_level
    FROM access_rows
    ORDER BY trip_id, access_rank
)
SELECT
    a.trip_id                                   AS "TripId",
    a.name                                      AS "Name",
    a.description                               AS "Description",
    a.start_date                                AS "StartDate",
    a.end_date                                  AS "EndDate",
    a.updated_at_utc                            AS "UpdatedAtUtc",
    a.access_level                              AS "AccessLevel",
    (l.leg_count + i.item_count)                AS "ItemCount",
    (l.travel_leg_count + i.item_count)         AS "PlannedItemCount",
    i.unassigned_count                          AS "UnassignedItemCount",
    z.stay_zone                                 AS "StayStartZoneId",
    z.travel_zone                               AS "TravelEndZoneId",
    z.item_zone                                 AS "ItemStartZoneId",
    LEAST(l.next_unfinished_utc, i.next_unfinished_utc) AS "NextUnfinishedStartUtc"
FROM accessible a
CROSS JOIN LATERAL (
    SELECT
        COUNT(*)::int                                            AS leg_count,
        (COUNT(*) FILTER (WHERE tl.leg_kind = 'travel'))::int    AS travel_leg_count,
        MIN(tl.start_at) FILTER (WHERE tl.leg_kind = 'travel'
                                   AND COALESCE(tl.end_at, tl.start_at) >= @NowUtc) AS next_unfinished_utc
    FROM trip_legs tl
    WHERE tl.owner_user_id = a.owner_user_id AND tl.trip_id = a.trip_id
) l
CROSS JOIN LATERAL (
    SELECT
        COUNT(*)::int                                            AS item_count,
        (COUNT(*) FILTER (WHERE ti.trip_leg_id IS NULL))::int    AS unassigned_count,
        MIN(ti.starts_at) FILTER (WHERE COALESCE(ti.ends_at, ti.starts_at) >= @NowUtc) AS next_unfinished_utc
    FROM tracked_items ti
    WHERE ti.owner_user_id = a.owner_user_id AND ti.trip_id = a.trip_id
) i
CROSS JOIN LATERAL (
    SELECT
        (SELECT sl.start_time_zone_id
         FROM trip_legs sl
         WHERE sl.owner_user_id = a.owner_user_id AND sl.trip_id = a.trip_id AND sl.leg_kind = 'stay'
         ORDER BY sl.start_at, sl.sort_order, sl.trip_leg_id
         LIMIT 1) AS stay_zone,
        (SELECT tv.end_time_zone_id
         FROM trip_legs tv
         WHERE tv.owner_user_id = a.owner_user_id AND tv.trip_id = a.trip_id AND tv.leg_kind = 'travel'
         ORDER BY tv.start_at, tv.sort_order, tv.trip_leg_id
         LIMIT 1) AS travel_zone,
        (SELECT it.start_time_zone_id
         FROM tracked_items it
         WHERE it.owner_user_id = a.owner_user_id AND it.trip_id = a.trip_id
         ORDER BY it.starts_at, it.sort_order, it.tracked_item_id
         LIMIT 1) AS item_zone
) z
ORDER BY a.trip_id;

SELECT COUNT(*)::int AS "PendingDraftCount"
FROM parsed_item_drafts
WHERE user_id = @UserId AND review_status = 'pending_review';

SELECT time_zone_id AS "TimeZoneId"
FROM users
WHERE user_id = @UserId;
