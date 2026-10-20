-- The Trips page filters before counting/pagination. EXISTS keeps accessible shared trips
-- unique if a user was granted access by both identity and email.
WITH filtered_trips AS (
    SELECT
        t.trip_id,
        t.name,
        left(t.description, 500) AS description,
        t.start_date,
        t.end_date,
        t.updated_at_utc,
        CASE
            WHEN t.owner_user_id = @OwnerUserId THEN 'owner'::text
            WHEN EXISTS (
                SELECT 1
                FROM trip_shares viewer_share
                WHERE viewer_share.trip_id = t.trip_id
                  AND viewer_share.access_level = 'viewer'
                  AND (
                      viewer_share.member_user_id = @OwnerUserId
                      OR (@CallerEmail IS NOT NULL
                          AND viewer_share.member_email IS NOT NULL
                          AND lower(viewer_share.member_email) = lower(@CallerEmail))
                  )
            ) THEN 'viewer'::text
            ELSE 'collaborator'::text
        END AS access_level,
        (t.owner_user_id = @OwnerUserId) AS is_owner
    FROM trips t
    WHERE (
        (@Scope IN ('accessible', 'owned') AND t.owner_user_id = @OwnerUserId)
        OR
        (@Scope IN ('accessible', 'shared')
         AND t.owner_user_id <> @OwnerUserId
         AND EXISTS (
             SELECT 1
             FROM trip_shares matching_share
             WHERE matching_share.trip_id = t.trip_id
               AND (
                   matching_share.member_user_id = @OwnerUserId
                   OR (@CallerEmail IS NOT NULL
                       AND matching_share.member_email IS NOT NULL
                       AND lower(matching_share.member_email) = lower(@CallerEmail))
               )
         ))
    )
      AND (
          @Search IS NULL
          OR t.name ILIKE '%' || @Search || '%' ESCAPE '\'
          OR COALESCE(t.description, '') ILIKE '%' || @Search || '%' ESCAPE '\'
      )
      AND (CAST(@DateFrom AS date) IS NULL OR t.end_date >= CAST(@DateFrom AS date))
      AND (CAST(@DateTo AS date) IS NULL OR t.start_date <= CAST(@DateTo AS date))
),
item_counts AS (
    SELECT trip_id, COUNT(*)::int AS item_count FROM trip_legs GROUP BY trip_id
    UNION ALL
    SELECT trip_id, COUNT(*)::int AS item_count FROM tracked_items GROUP BY trip_id
),
trip_rows AS (
    SELECT
        f.trip_id AS "TripId",
        f.name AS "Name",
        f.description AS "Description",
        f.start_date AS "StartDate",
        f.end_date AS "EndDate",
        f.updated_at_utc AS "UpdatedAtUtc",
        COALESCE(SUM(c.item_count), 0)::int AS "ItemCount",
        f.access_level AS "AccessLevel",
        f.is_owner AS "IsOwner"
    FROM filtered_trips f
    LEFT JOIN item_counts c ON c.trip_id = f.trip_id
    GROUP BY f.trip_id, f.name, f.description, f.start_date, f.end_date,
             f.updated_at_utc, f.access_level, f.is_owner
),
page_rows AS (
    SELECT *
    FROM trip_rows
    ORDER BY "StartDate" DESC, "TripId" ASC
    LIMIT @Limit OFFSET @Offset
),
filtered_count AS (
    SELECT COUNT(*)::int AS total_count FROM filtered_trips
)
SELECT
    p."TripId",
    p."Name",
    p."Description",
    p."StartDate",
    p."EndDate",
    p."UpdatedAtUtc",
    p."ItemCount",
    p."AccessLevel",
    p."IsOwner",
    total.total_count AS "TotalCount"
FROM filtered_count total
LEFT JOIN page_rows p ON TRUE;
