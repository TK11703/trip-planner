using Dapper;
using Npgsql;
using TripPlanner.Contracts.Trips;
using TripPlanner.Database.Sql;
using TripPlanner.Database.Tests.Infrastructure;
using TripPlanner.Database.Trips;
using Xunit;

namespace TripPlanner.Database.Tests.Trips;

[Trait("Category", "DatabaseIntegration")]
[Collection(SharedPostgres.Name)]
public sealed class TripScopedListTests
{
    private readonly PostgresFixture _fixture;
    private readonly TripCommandRepository _commands;
    private readonly TripReadRepository _reads;

    public TripScopedListTests(PostgresFixture fixture)
    {
        _fixture = fixture;
        var factory = new StubConnectionFactory(fixture.ConnectionString);
        var sql = new SqlFileProvider();
        _commands = new TripCommandRepository(factory, sql);
        _reads = new TripReadRepository(factory, sql);
    }

    [Fact]
    public async Task OwnedAndSharedScopesAreDisjointAndDeduplicateMatchingShares()
    {
        var caller = $"scoped-{Guid.NewGuid():N}";
        var owner = $"owner-{Guid.NewGuid():N}";
        var email = $"traveler-{Guid.NewGuid():N}@example.test";
        var owned = await SeedAsync(caller, "owned");
        var shared = await SeedAsync(owner, "shared");
        var selfShared = await SeedAsync(caller, "self-shared");

        await using var connection = new NpgsqlConnection(_fixture.ConnectionString);
        await connection.OpenAsync();
        await connection.ExecuteAsync(
            """
            INSERT INTO trip_shares (trip_id, member_user_id, member_email, access_level, created_by_user_id)
            VALUES (@shared, @caller, @email, 'collaborator', @owner),
                   (@selfShared, @caller, @email, 'viewer', @caller);
            """, new { shared, selfShared, caller, owner, email });

        var ownedPage = await _reads.GetScopedPageAsync(caller, email, TripListScope.Owned, 1, 12, default);
        var sharedPage = await _reads.GetScopedPageAsync(caller, email, TripListScope.Shared, 1, 12, default);

        Assert.Equal(new[] { owned, selfShared }.OrderBy(id => id), ownedPage.Trips.Select(trip => trip.TripId).OrderBy(id => id));
        Assert.Equal([shared], sharedPage.Trips.Select(trip => trip.TripId));
        Assert.Equal(TripAccessLevel.Collaborator, Assert.Single(sharedPage.Trips).AccessLevel);
        Assert.All(ownedPage.Trips, trip => Assert.True(trip.IsOwner));
        Assert.False(Assert.Single(sharedPage.Trips).IsOwner);
    }

    [Fact]
    public async Task SharedScopeMatchesEmailCaseInsensitivelyAndKeepsFilteredTotalForEmptyPage()
    {
        var caller = $"scoped-{Guid.NewGuid():N}";
        var owner = $"owner-{Guid.NewGuid():N}";
        var email = $"traveler-{Guid.NewGuid():N}@example.test";
        var trip = await SeedAsync(owner, new string('d', 600));

        await using var connection = new NpgsqlConnection(_fixture.ConnectionString);
        await connection.OpenAsync();
        await connection.ExecuteAsync(
            """
            INSERT INTO trip_shares (trip_id, member_user_id, member_email, access_level, created_by_user_id)
            VALUES (@trip, @other, upper(@email), 'viewer', @owner),
                   (@trip, @caller, NULL, 'collaborator', @owner);
            INSERT INTO trip_legs (
                trip_id, owner_user_id, title, start_at, start_local, start_time_zone_id,
                end_local, end_time_zone_id)
            VALUES (@trip, @owner, 'Leg', now(), now() AT TIME ZONE 'UTC', 'UTC',
                now() AT TIME ZONE 'UTC', 'UTC');
            INSERT INTO tracked_items (
                trip_id, owner_user_id, item_type, title, starts_at, start_local,
                start_time_zone_id, display_color)
            VALUES (@trip, @owner, 'event', 'Item', now(), now() AT TIME ZONE 'UTC',
                'UTC', 'slate');
            """, new { trip, caller, other = $"other-{Guid.NewGuid():N}", owner, email });

        var first = await _reads.GetScopedPageAsync(caller, email, TripListScope.Shared, 1, 12, default);
        var pastEnd = await _reads.GetScopedPageAsync(caller, email, TripListScope.Shared, int.MaxValue, 50, default);
        var noEmail = await _reads.GetScopedPageAsync($"missing-{Guid.NewGuid():N}", null, TripListScope.Shared, 1, 12, default);

        var summary = Assert.Single(first.Trips);
        Assert.Equal(TripAccessLevel.Viewer, summary.AccessLevel);
        Assert.Equal(2, summary.ItemCount);
        Assert.Equal(500, summary.Description!.Length);
        Assert.Empty(pastEnd.Trips);
        Assert.Equal(1, pastEnd.TotalCount);
        Assert.Empty(noEmail.Trips);
        Assert.Equal(0, noEmail.TotalCount);
    }

    [Fact]
    public async Task EmailOnlySharesRequireAnEmailAndDisappearsWhenMembershipIsRevoked()
    {
        var caller = $"scoped-{Guid.NewGuid():N}";
        var owner = $"owner-{Guid.NewGuid():N}";
        var email = $"traveler-{Guid.NewGuid():N}@example.test";
        var trip = await SeedAsync(owner, "Email invitation");

        await using var connection = new NpgsqlConnection(_fixture.ConnectionString);
        await connection.OpenAsync();
        await connection.ExecuteAsync(
            """
            INSERT INTO trip_shares (trip_id, member_user_id, member_email, access_level, created_by_user_id)
            VALUES (@trip, @otherMember, @email, 'viewer', @owner);
            """, new { trip, otherMember = $"external-{Guid.NewGuid():N}", email, owner });

        var withClaimEmail = await _reads.GetScopedPageAsync(caller, email.ToUpperInvariant(), TripListScope.Shared, 1, 12, default);
        var withoutClaimEmail = await _reads.GetScopedPageAsync(caller, null, TripListScope.Shared, 1, 12, default);
        Assert.Equal(trip, Assert.Single(withClaimEmail.Trips).TripId);
        Assert.Empty(withoutClaimEmail.Trips);

        await connection.ExecuteAsync("DELETE FROM trip_shares WHERE trip_id = @trip", new { trip });
        var afterRevocation = await _reads.GetScopedPageAsync(caller, email, TripListScope.Shared, 1, 12, default);
        Assert.Empty(afterRevocation.Trips);
        Assert.Equal(0, afterRevocation.TotalCount);
    }

    [Fact]
    public async Task SharedPaginationIsStableAndReflectsRevocationAndTripDeletion()
    {
        var caller = $"scoped-{Guid.NewGuid():N}";
        var owner = $"owner-{Guid.NewGuid():N}";
        var tripIds = new[]
        {
            await SeedAsync(owner, "First"),
            await SeedAsync(owner, "Second"),
            await SeedAsync(owner, "Third")
        };

        await using var connection = new NpgsqlConnection(_fixture.ConnectionString);
        await connection.OpenAsync();
        await connection.ExecuteAsync(
            """
            INSERT INTO trip_shares (trip_id, member_user_id, access_level, created_by_user_id)
            SELECT trip_id, @caller, 'viewer', @owner FROM trips WHERE trip_id = ANY(@tripIds);
            """, new { caller, owner, tripIds });

        var expected = (await connection.QueryAsync<Guid>(
            "SELECT trip_id FROM trips WHERE trip_id = ANY(@tripIds) ORDER BY start_date DESC, trip_id ASC",
            new { tripIds })).ToArray();
        var firstPage = await _reads.GetScopedPageAsync(caller, null, TripListScope.Shared, 1, 2, default);
        var lastPage = await _reads.GetScopedPageAsync(caller, null, TripListScope.Shared, 2, 2, default);
        Assert.Equal(expected[..2], firstPage.Trips.Select(trip => trip.TripId));
        Assert.Equal(expected[2], Assert.Single(lastPage.Trips).TripId);
        Assert.Equal(3, firstPage.TotalCount);
        Assert.Equal(3, lastPage.TotalCount);

        await connection.ExecuteAsync("DELETE FROM trip_shares WHERE trip_id = @revokedTrip", new { revokedTrip = expected[0] });
        var afterRevocation = await _reads.GetScopedPageAsync(caller, null, TripListScope.Shared, 1, 50, default);
        Assert.Equal(expected[1..], afterRevocation.Trips.Select(trip => trip.TripId));
        Assert.Equal(2, afterRevocation.TotalCount);

        await connection.ExecuteAsync("DELETE FROM trips WHERE trip_id = @deletedTrip", new { deletedTrip = expected[1] });
        var afterDeletion = await _reads.GetScopedPageAsync(caller, null, TripListScope.Shared, 1, 50, default);
        Assert.Equal([expected[2]], afterDeletion.Trips.Select(trip => trip.TripId));
        Assert.Equal(1, afterDeletion.TotalCount);
    }

    private Task<Guid> SeedAsync(string owner, string name)
        => _commands.InsertAsync(owner,
            new CreateTripRequest(name, name.Length > 100 ? name : null, new DateOnly(2026, 7, 10), new DateOnly(2026, 7, 20)),
            DateTimeOffset.UtcNow, default);
}
