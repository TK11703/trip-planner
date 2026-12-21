using Dapper;
using TripPlanner.Api.Tests.Infrastructure;

namespace TripPlanner.Api.Tests.Dashboard;

/// <summary>Parameterized inserts for the dashboard endpoint tests. It removes what it seeded when disposed so the
/// container shared by every <c>ApiPostgres</c> class is left as it was found.</summary>
public sealed class DashboardApiSeed(PostgresApiFactory factory) : IAsyncDisposable
{
    private readonly List<Guid> _trips = [];
    private readonly List<string> _users = [];
    private readonly List<string> _prefixes = [];

    public async Task EnsureUserAsync(string userId, string timeZoneId = "UTC")
    {
        _users.Add(userId);
        await using var conn = await factory.OpenAsync();
        await conn.ExecuteAsync(
            """
            INSERT INTO users (user_id, time_zone_id) VALUES (@userId, @timeZoneId)
            ON CONFLICT (user_id) DO UPDATE SET time_zone_id = EXCLUDED.time_zone_id;
            """, new { userId, timeZoneId });
    }

    public async Task<Guid> AddTripAsync(string ownerId, string name, string start, string end)
    {
        await using var conn = await factory.OpenAsync();
        var tripId = await conn.ExecuteScalarAsync<Guid>(
            """
            INSERT INTO trips (owner_user_id, name, start_date, end_date)
            VALUES (@ownerId, @name, CAST(@start AS date), CAST(@end AS date))
            RETURNING trip_id;
            """, new { ownerId, name, start, end });
        _trips.Add(tripId);
        return tripId;
    }

    public async Task<Guid> AddLegAsync(
        string ownerId, Guid tripId, string kind, DateTimeOffset startUtc, DateTimeOffset endUtc,
        string startZone = "UTC", string endZone = "UTC", string? mode = null, string title = "Leg")
    {
        await using var conn = await factory.OpenAsync();
        return await conn.ExecuteScalarAsync<Guid>(
            """
            INSERT INTO trip_legs (
                trip_id, owner_user_id, title, origin, start_at, end_at,
                start_local, start_time_zone_id, end_local, end_time_zone_id, leg_kind, transportation_mode)
            VALUES (
                @tripId, @ownerId, @title, CASE WHEN @kind = 'travel' THEN 'Origin' ELSE NULL END, @startUtc, @endUtc,
                @startUtc AT TIME ZONE @startZone, @startZone, @endUtc AT TIME ZONE @endZone, @endZone, @kind, @mode)
            RETURNING trip_leg_id;
            """,
            new { tripId, ownerId, title, kind, startUtc = startUtc.UtcDateTime, endUtc = endUtc.UtcDateTime, startZone, endZone, mode });
    }

    public async Task<Guid> AddItemAsync(
        string ownerId, Guid tripId, DateTimeOffset startsAtUtc, Guid? legId = null, string zone = "UTC", string title = "Item")
    {
        await using var conn = await factory.OpenAsync();
        return await conn.ExecuteScalarAsync<Guid>(
            """
            INSERT INTO tracked_items (
                trip_id, owner_user_id, trip_leg_id, item_type, title,
                starts_at, start_local, start_time_zone_id, display_color)
            VALUES (
                @tripId, @ownerId, @legId, 'event', @title,
                @startsAtUtc, @startsAtUtc AT TIME ZONE @zone, @zone, 'slate')
            RETURNING tracked_item_id;
            """, new { tripId, ownerId, legId, title, startsAtUtc = startsAtUtc.UtcDateTime, zone });
    }

    public async Task ShareAsync(Guid tripId, string createdBy, string memberUserId, string accessLevel, string? memberEmail = null)
    {
        await using var conn = await factory.OpenAsync();
        await conn.ExecuteAsync(
            """
            INSERT INTO trip_shares (trip_id, member_user_id, member_email, access_level, created_by_user_id)
            VALUES (@tripId, @memberUserId, @memberEmail, @accessLevel, @createdBy);
            """, new { tripId, createdBy, memberUserId, accessLevel, memberEmail });
    }

    public async Task AddDraftAsync(string userId, string reviewStatus = "pending_review")
    {
        _users.Add(userId);
        await using var conn = await factory.OpenAsync();
        await conn.ExecuteAsync(
            """
            WITH email AS (
                INSERT INTO inbox_emails (user_id, sender, subject, received_at, dedupe_hash, parse_status)
                VALUES (@userId, 'sender@example.test', 'Subject', now(), gen_random_uuid()::text, 'parsed')
                RETURNING inbox_email_id
            )
            INSERT INTO parsed_item_drafts (inbox_email_id, user_id, review_status)
            SELECT inbox_email_id, @userId, @reviewStatus FROM email;
            """, new { userId, reviewStatus });
    }

    /// <summary>Many trips for one owner, each with <paramref name="itemsPerTrip"/> items, one stay leg, and a fifth of
    /// the items unassigned. Trips are named <c>{prefix} {n}</c> and start on consecutive days from 2027-07-01.</summary>
    public async Task<string> AddBulkTripsAsync(string ownerId, int trips, int itemsPerTrip, int daysBetweenStarts = 1)
    {
        var prefix = $"bulk-{Guid.NewGuid():N}";
        _prefixes.Add(prefix);
        await using var conn = await factory.OpenAsync();
        await conn.ExecuteAsync(
            """
            INSERT INTO trips (trip_id, owner_user_id, name, start_date, end_date)
            SELECT md5(@prefix || ':' || g)::uuid, @ownerId, @prefix || ' ' || g,
                   DATE '2027-07-01' + g * @daysBetweenStarts, DATE '2027-07-03' + g * @daysBetweenStarts
            FROM generate_series(1, @trips) g;

            INSERT INTO trip_legs (trip_leg_id, trip_id, owner_user_id, title, start_at, end_at,
                                   start_local, start_time_zone_id, end_local, end_time_zone_id, leg_kind)
            SELECT md5(t.trip_id::text || 'stay')::uuid, t.trip_id, t.owner_user_id, 'Stay',
                   t.start_date::timestamptz, t.end_date::timestamptz,
                   t.start_date::timestamp, 'UTC', t.end_date::timestamp, 'UTC', 'stay'
            FROM trips t WHERE t.name LIKE @prefix || ' %';

            INSERT INTO tracked_items (trip_id, owner_user_id, trip_leg_id, item_type, title,
                                       starts_at, ends_at, start_local, start_time_zone_id, display_color, sort_order)
            SELECT t.trip_id, t.owner_user_id,
                   CASE WHEN n % 5 = 0 THEN NULL ELSE md5(t.trip_id::text || 'stay')::uuid END,
                   'event', 'Item ' || n,
                   t.start_date::timestamptz + n * interval '1 hour',
                   t.start_date::timestamptz + n * interval '1 hour' + interval '30 minutes',
                   t.start_date::timestamp + n * interval '1 hour', 'UTC', 'slate', n
            FROM trips t CROSS JOIN generate_series(1, @itemsPerTrip) n
            WHERE t.name LIKE @prefix || ' %';
            """, new { prefix, ownerId, trips, itemsPerTrip, daysBetweenStarts });
        return prefix;
    }

    /// <summary>The SC-005 data set: <paramref name="ownedTrips"/> owned plus <paramref name="sharedTrips"/> shared-in trips
    /// with <paramref name="itemsPerTrip"/> items each, and <paramref name="noiseShares"/> shares between other people.</summary>
    public async Task SeedLargeAccountAsync(
        string userId, string email, int ownedTrips = 120, int sharedTrips = 80, int itemsPerTrip = 25, int noiseShares = 300)
    {
        var otherOwner = $"bulk-owner-{Guid.NewGuid():N}";
        var prefix = $"bulk-{Guid.NewGuid():N}";
        _prefixes.Add(prefix);
        await using var conn = await factory.OpenAsync();
        await conn.ExecuteAsync(
            """
            INSERT INTO trips (trip_id, owner_user_id, name, start_date, end_date)
            SELECT md5(@prefix || ':' || g)::uuid,
                   CASE WHEN g <= @ownedTrips THEN @userId ELSE @otherOwner END,
                   @prefix || ' ' || g,
                   DATE '2027-01-01' + g * 4, DATE '2027-01-01' + g * 4 + 2
            FROM generate_series(1, @ownedTrips + @sharedTrips + @noiseShares) g;

            INSERT INTO trip_shares (trip_id, member_user_id, member_email, access_level, created_by_user_id)
            SELECT md5(@prefix || ':' || g)::uuid,
                   CASE WHEN g <= @ownedTrips + @sharedTrips THEN @userId ELSE 'noise-' || g END,
                   CASE WHEN g <= @ownedTrips + @sharedTrips AND g % 2 = 0 THEN @email ELSE 'noise-' || g || '@example.test' END,
                   CASE WHEN g % 3 = 0 THEN 'collaborator' ELSE 'viewer' END,
                   @otherOwner
            FROM generate_series(@ownedTrips + 1, @ownedTrips + @sharedTrips + @noiseShares) g;

            INSERT INTO trip_legs (trip_leg_id, trip_id, owner_user_id, title, origin, start_at, end_at,
                                   start_local, start_time_zone_id, end_local, end_time_zone_id, leg_kind, transportation_mode)
            SELECT md5(t.trip_id::text || kind)::uuid, t.trip_id, t.owner_user_id, kind || ' leg',
                   CASE WHEN kind = 'travel' THEN 'Origin' END,
                   t.start_date::timestamptz, t.end_date::timestamptz,
                   t.start_date::timestamp, 'UTC', t.end_date::timestamp, 'UTC',
                   kind, CASE WHEN kind = 'travel' THEN 'flight' END
            FROM trips t CROSS JOIN (VALUES ('stay'), ('travel')) AS k(kind)
            WHERE t.name LIKE @prefix || ' %';

            INSERT INTO tracked_items (trip_id, owner_user_id, trip_leg_id, item_type, title,
                                       starts_at, ends_at, start_local, start_time_zone_id, display_color, sort_order)
            SELECT t.trip_id, t.owner_user_id,
                   CASE WHEN n % 5 = 0 THEN NULL ELSE md5(t.trip_id::text || 'stay')::uuid END,
                   'event', 'Item ' || n,
                   t.start_date::timestamptz + n * interval '1 hour',
                   t.start_date::timestamptz + n * interval '1 hour' + interval '30 minutes',
                   t.start_date::timestamp + n * interval '1 hour', 'UTC', 'slate', n
            FROM trips t CROSS JOIN generate_series(1, @itemsPerTrip) n
            WHERE t.name LIKE @prefix || ' %'
              AND (t.owner_user_id = @userId
                   OR t.trip_id IN (SELECT trip_id FROM trip_shares WHERE member_user_id = @userId));
            """,
            new { prefix, userId, email, otherOwner, ownedTrips, sharedTrips, noiseShares, itemsPerTrip });
    }

    public async ValueTask DisposeAsync()
    {
        await using var conn = await factory.OpenAsync();
        await conn.ExecuteAsync(
            """
            DELETE FROM trips WHERE trip_id = ANY(@trips) OR name LIKE ANY(SELECT p || ' %' FROM unnest(@prefixes) AS p);
            DELETE FROM inbox_emails WHERE user_id = ANY(@users);
            DELETE FROM users WHERE user_id = ANY(@users);
            """, new { trips = _trips.ToArray(), prefixes = _prefixes.ToArray(), users = _users.ToArray() });
    }
}
