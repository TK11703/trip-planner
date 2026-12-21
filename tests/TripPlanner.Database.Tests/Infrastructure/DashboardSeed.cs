using Dapper;
using Npgsql;

namespace TripPlanner.Database.Tests.Infrastructure;

/// <summary>Fast, parameterized inserts for the dashboard repository, round-trip and plan tests. Every call seeds
/// its own ids; nothing assumes an empty table.</summary>
public sealed class DashboardSeed(string connectionString) : IAsyncDisposable
{
    private readonly List<Guid> _trips = [];
    private readonly List<string> _users = [];
    private readonly List<string> _prefixes = [];

    public async Task EnsureUserAsync(string userId, string timeZoneId = "UTC")
    {
        _users.Add(userId);
        await using var conn = await OpenAsync();
        await conn.ExecuteAsync(
            """
            INSERT INTO users (user_id, time_zone_id) VALUES (@userId, @timeZoneId)
            ON CONFLICT (user_id) DO UPDATE SET time_zone_id = EXCLUDED.time_zone_id;
            """, new { userId, timeZoneId });
    }

    public async Task<Guid> AddTripAsync(string ownerId, string name, DateOnly start, DateOnly end, string? description = null)
    {
        await using var conn = await OpenAsync();
        var tripId = await conn.ExecuteScalarAsync<Guid>(
            """
            INSERT INTO trips (owner_user_id, name, description, start_date, end_date)
            VALUES (@ownerId, @name, @description, @start, @end)
            RETURNING trip_id;
            """,
            new { ownerId, name, description, start = start.ToDateTime(TimeOnly.MinValue), end = end.ToDateTime(TimeOnly.MinValue) });
        _trips.Add(tripId);
        return tripId;
    }

    /// <summary>Adds a stay or travel leg. Local times are derived from the UTC instants in the given zones
    /// unless an explicit local value is supplied.</summary>
    public async Task<Guid> AddLegAsync(
        string ownerId,
        Guid tripId,
        string kind,
        DateTimeOffset startUtc,
        DateTimeOffset? endUtc,
        string startZone = "UTC",
        string endZone = "UTC",
        string? mode = null,
        string title = "Leg",
        int sortOrder = 0)
    {
        await using var conn = await OpenAsync();
        return await conn.ExecuteScalarAsync<Guid>(
            """
            INSERT INTO trip_legs (
                trip_id, owner_user_id, title, origin, start_at, end_at,
                start_local, start_time_zone_id, end_local, end_time_zone_id,
                sort_order, leg_kind, transportation_mode)
            VALUES (
                @tripId, @ownerId, @title, CASE WHEN @kind = 'travel' THEN 'Origin' ELSE NULL END, @startUtc, @endUtc,
                @startUtc AT TIME ZONE @startZone, @startZone,
                COALESCE(@endUtc, @startUtc) AT TIME ZONE @endZone, @endZone,
                @sortOrder, @kind, @mode)
            RETURNING trip_leg_id;
            """,
            new { tripId, ownerId, title, kind, startUtc = startUtc.ToUniversalTime(), endUtc = endUtc?.ToUniversalTime(), startZone, endZone, sortOrder, mode });
    }

    public async Task<Guid> AddItemAsync(
        string ownerId,
        Guid tripId,
        DateTimeOffset startsAtUtc,
        DateTimeOffset? endsAtUtc = null,
        Guid? legId = null,
        string zone = "UTC",
        string type = "event",
        string title = "Item",
        int sortOrder = 0,
        DateTime? startLocal = null)
    {
        await using var conn = await OpenAsync();
        return await conn.ExecuteScalarAsync<Guid>(
            """
            INSERT INTO tracked_items (
                trip_id, owner_user_id, trip_leg_id, item_type, title,
                starts_at, ends_at, start_local, start_time_zone_id, display_color, sort_order)
            VALUES (
                @tripId, @ownerId, @legId, @type, @title,
                @startsAtUtc, @endsAtUtc, COALESCE(@startLocal, @startsAtUtc AT TIME ZONE @zone), @zone, 'slate', @sortOrder)
            RETURNING tracked_item_id;
            """,
            new { tripId, ownerId, legId, type, title, startsAtUtc = startsAtUtc.ToUniversalTime(), endsAtUtc = endsAtUtc?.ToUniversalTime(), zone, sortOrder, startLocal });
    }

    public async Task ShareAsync(Guid tripId, string createdBy, string memberUserId, string accessLevel, string? memberEmail = null)
    {
        await using var conn = await OpenAsync();
        await conn.ExecuteAsync(
            """
            INSERT INTO trip_shares (trip_id, member_user_id, member_email, access_level, created_by_user_id)
            VALUES (@tripId, @memberUserId, @memberEmail, @accessLevel, @createdBy);
            """, new { tripId, createdBy, memberUserId, accessLevel, memberEmail });
    }

    public async Task AddDraftAsync(string userId, string reviewStatus = "pending_review")
    {
        _users.Add(userId);
        await using var conn = await OpenAsync();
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

    /// <summary>The SC-005 data set: <paramref name="ownedTrips"/> owned trips and <paramref name="sharedTrips"/> trips
    /// shared in from another owner, <paramref name="itemsPerTrip"/> items on every accessible trip (a fifth of them
    /// unassigned), one stay and one travel leg per trip, and <paramref name="noiseShares"/> shares between
    /// other people so the share arm filters a realistically sized table.</summary>
    public async Task SeedLargeAccountAsync(
        string userId,
        string email,
        int ownedTrips = 120,
        int sharedTrips = 80,
        int itemsPerTrip = 25,
        int noiseShares = 300)
    {
        var otherOwner = $"bulk-owner-{Guid.NewGuid():N}";
        var prefix = $"bulk-{Guid.NewGuid():N}";
        _prefixes.Add(prefix);
        await using var conn = await OpenAsync();
        await conn.ExecuteAsync(
            """
            INSERT INTO trips (trip_id, owner_user_id, name, start_date, end_date)
            SELECT md5(@prefix || ':' || g)::uuid,
                   CASE WHEN g <= @ownedTrips THEN @userId ELSE @otherOwner END,
                   @prefix || ' ' || g,
                   DATE '2027-01-01' + g * 4,
                   DATE '2027-01-01' + g * 4 + 2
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
            FROM trips t
            CROSS JOIN (VALUES ('stay'), ('travel')) AS k(kind)
            WHERE t.name LIKE @prefix || '%';

            INSERT INTO tracked_items (trip_id, owner_user_id, trip_leg_id, item_type, title,
                                       starts_at, ends_at, start_local, start_time_zone_id, display_color, sort_order)
            SELECT t.trip_id, t.owner_user_id,
                   CASE WHEN n % 5 = 0 THEN NULL ELSE md5(t.trip_id::text || 'stay')::uuid END,
                   'event', 'Item ' || n,
                   t.start_date::timestamptz + n * interval '1 hour',
                   t.start_date::timestamptz + n * interval '1 hour' + interval '30 minutes',
                   t.start_date::timestamp + n * interval '1 hour', 'UTC', 'slate', n
            FROM trips t
            CROSS JOIN generate_series(1, @itemsPerTrip) n
            WHERE t.name LIKE @prefix || '%'
              AND (t.owner_user_id = @userId
                   OR t.trip_id IN (SELECT trip_id FROM trip_shares WHERE member_user_id = @userId));
            """,
            new { prefix, userId, email, otherOwner, ownedTrips, sharedTrips, noiseShares, itemsPerTrip });
    }

    /// <summary>Removes everything this instance seeded, so the shared container is left as it was found: other
    /// tests batch over all trips and must not be crowded out by hundreds of leftover rows.</summary>
    public async ValueTask DisposeAsync()
    {
        await using var conn = await OpenAsync();
        await conn.ExecuteAsync(
            """
            DELETE FROM trips WHERE trip_id = ANY(@trips) OR name LIKE ANY(SELECT p || ' %' FROM unnest(@prefixes) AS p);
            DELETE FROM inbox_emails WHERE user_id = ANY(@users);
            DELETE FROM users WHERE user_id = ANY(@users);
            """, new { trips = _trips.ToArray(), prefixes = _prefixes.ToArray(), users = _users.ToArray() });
    }

    private async Task<NpgsqlConnection> OpenAsync()
    {
        var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync();
        return conn;
    }
}
