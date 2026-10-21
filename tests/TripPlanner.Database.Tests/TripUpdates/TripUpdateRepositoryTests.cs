using Dapper;
using Npgsql;
using TripPlanner.Contracts.Trips;
using TripPlanner.Contracts.TripUpdates;
using TripPlanner.Database.Sql;
using TripPlanner.Database.Tests.Infrastructure;
using TripPlanner.Database.TripSharing;
using TripPlanner.Database.TripUpdates;
using TripPlanner.Database.Trips;
using Xunit;

namespace TripPlanner.Database.Tests.TripUpdates;

[Trait("Category", "DatabaseIntegration")]
[Collection(SharedPostgres.Name)]
public sealed class TripUpdateRepositoryTests
{
    private readonly PostgresFixture _fixture;
    private readonly TripUpdateRepository _updates;
    private readonly TripCommandRepository _trips;
    private readonly TripSharingRepository _shares;

    public TripUpdateRepositoryTests(PostgresFixture fixture)
    {
        _fixture = fixture;
        var factory = new StubConnectionFactory(fixture.ConnectionString);
        var sql = new SqlFileProvider();
        _updates = new TripUpdateRepository(factory, sql);
        _trips = new TripCommandRepository(factory, sql);
        _shares = new TripSharingRepository(factory, sql);
    }

    [Fact]
    public async Task AddNote_IsAuthorizedAndIdempotentWithoutReplacingOriginal()
    {
        var owner = NewUser("owner");
        var collaborator = NewUser("collaborator");
        var viewer = NewUser("viewer");
        var tripId = await SeedTripAsync(owner);
        await SeedShareAsync(owner, tripId, collaborator, "collaborator");
        await SeedShareAsync(owner, tripId, viewer, "viewer");
        var requestId = Guid.NewGuid();
        var actor = new TripUpdateActorContext(collaborator, "collaborator@example.test", "Trip Collaborator");

        var created = await _updates.AddNoteAsync(owner, tripId, actor, requestId, "Bring tickets.", DateTimeOffset.UtcNow, default);
        var retry = await _updates.AddNoteAsync(owner, tripId, actor, requestId, "Bring tickets.", DateTimeOffset.UtcNow.AddMinutes(5), default);
        var conflict = await _updates.AddNoteAsync(owner, tripId, actor, requestId, "Different text.", DateTimeOffset.UtcNow, default);
        var denied = await _updates.AddNoteAsync(
            owner,
            tripId,
            new TripUpdateActorContext(viewer, "viewer@example.test", "Read Only"),
            Guid.NewGuid(),
            "Not allowed.",
            DateTimeOffset.UtcNow,
            default);

        Assert.Equal(TripUpdateNoteStatus.Created, created.Status);
        Assert.Equal(TripUpdateNoteStatus.Existing, retry.Status);
        Assert.Equal(created.Entry!.TripUpdateId, retry.Entry!.TripUpdateId);
        Assert.Equal(created.Entry.RecordedAtUtc, retry.Entry.RecordedAtUtc);
        Assert.Equal(TripUpdateNoteStatus.Conflict, conflict.Status);
        Assert.Equal(TripUpdateNoteStatus.NotFoundOrDenied, denied.Status);

        var page = await _updates.GetPageAsync(owner, tripId, collaborator, null, 50, null, default);
        var entry = Assert.Single(page.Items, item => item.Category == "note");
        Assert.True(page.IsAuthorized);
        Assert.Single(page.Items, item => item.Category == "audit");
        Assert.Equal("note", entry.Category);
        Assert.Equal("note.added", entry.Operation);
        Assert.Equal("trip", entry.SubjectType);
        Assert.Equal("Trip Collaborator", entry.ActorDisplayName);
        Assert.Equal("application", entry.WorkflowSource);
        Assert.Equal("Bring tickets.", entry.Message);
    }

    [Fact]
    public async Task Feed_IsStableAcrossEqualTimestampsAndSubjectLinksRequireLiveSameTripSubject()
    {
        var owner = NewUser("owner");
        var tripId = await SeedTripAsync(owner);
        var actor = new TripUpdateActorContext(owner, null, "Trip Owner");
        var timestamp = DateTimeOffset.UtcNow;
        for (var i = 0; i < 3; i++)
        {
            await _updates.AddNoteAsync(owner, tripId, actor, Guid.NewGuid(), $"Note {i}", timestamp, default);
        }

        var first = await _updates.GetPageAsync(owner, tripId, owner, null, 2, null, default);
        Assert.True(first.IsAuthorized);
        Assert.Equal(2, first.Items.Count);
        Assert.True(first.HasMore);
        var nextCursor = new TripUpdateCursor(tripId, first.Items[^1].RecordedAtUtc, first.Items[^1].TripUpdateId);
        var second = await _updates.GetPageAsync(owner, tripId, owner, null, 2, nextCursor, default);
        Assert.Equal(2, second.Items.Count);
        Assert.Single(second.Items, item => item.Category == "note");
        Assert.False(second.HasMore);

        var repeated = await _updates.GetPageAsync(owner, tripId, owner, null, 2, null, default);
        Assert.Equal(first.Items.Select(x => x.TripUpdateId), repeated.Items.Select(x => x.TripUpdateId));

        var liveLegId = await SeedLegAsync(owner, tripId, "Live flight");
        var deletedLegId = await SeedLegAsync(owner, tripId, "Deleted hotel");
        await InsertLegUpdateAsync(tripId, owner, liveLegId, "Live flight");
        await InsertLegUpdateAsync(tripId, owner, deletedLegId, "Deleted hotel");
        await DeleteLegAsync(deletedLegId, tripId, owner);

        var all = await _updates.GetPageAsync(owner, tripId, owner, null, 100, null, default);
        Assert.True(all.Items.Single(x => x.SubjectId == liveLegId).SubjectAvailable);
        Assert.False(all.Items.Single(x => x.SubjectId == deletedLegId).SubjectAvailable);

        var stranger = await _updates.GetPageAsync(owner, tripId, NewUser("stranger"), null, 50, null, default);
        Assert.False(stranger.IsAuthorized);
        Assert.Empty(stranger.Items);
    }

    [Fact]
    public async Task Migration_ConstrainsCategoriesAndTripDeletionCascadesUpdates()
    {
        var owner = NewUser("owner");
        var tripId = await SeedTripAsync(owner);
        var actor = new TripUpdateActorContext(owner, null, "Owner");
        await _updates.AddNoteAsync(owner, tripId, actor, Guid.NewGuid(), "A note.", DateTimeOffset.UtcNow, default);

        await using (var connection = new NpgsqlConnection(_fixture.ConnectionString))
        {
            await connection.OpenAsync();
            await Assert.ThrowsAsync<PostgresException>(() => connection.ExecuteAsync(
                """
                INSERT INTO trip_updates (
                    trip_update_id, trip_id, category, operation, subject_type, subject_id, subject_title,
                    message, actor_user_id, workflow_source, recorded_at_utc)
                VALUES (@Id, @TripId, 'unknown', 'trip.created', 'trip', @TripId, 'Trip',
                    'Invalid category', @Owner, 'application', now())
                """,
                new { Id = Guid.NewGuid(), TripId = tripId, Owner = owner }));

            Assert.Equal(1, await connection.ExecuteAsync(
                "DELETE FROM trips WHERE trip_id = @TripId AND owner_user_id = @Owner",
                new { TripId = tripId, Owner = owner }));
            Assert.Equal(0, await connection.ExecuteScalarAsync<int>(
                "SELECT count(*) FROM trip_updates WHERE trip_id = @TripId",
                new { TripId = tripId }));
        }

        var afterDelete = await _updates.GetPageAsync(owner, tripId, owner, null, 50, null, default);
        Assert.False(afterDelete.IsAuthorized);
        Assert.Empty(afterDelete.Items);
    }

    private async Task<Guid> SeedTripAsync(string owner)
        => await _trips.InsertAsync(
            owner,
            new CreateTripRequest("Trip updates test", null, new DateOnly(2026, 7, 10), new DateOnly(2026, 7, 20)),
            DateTimeOffset.UtcNow,
            default);

    private async Task SeedShareAsync(string owner, Guid tripId, string member, string level)
    {
        await using var connection = new NpgsqlConnection(_fixture.ConnectionString);
        await connection.OpenAsync();
        await connection.ExecuteAsync(
            """
            INSERT INTO trip_shares (trip_id, member_user_id, member_display_name, member_email, access_level, created_by_user_id)
            VALUES (@TripId, @Member, @Member, @Email, @Level, @Owner)
            """,
            new { TripId = tripId, Member = member, Email = $"{member}@example.test", Level = level, Owner = owner });
    }

    private async Task<Guid> SeedLegAsync(string owner, Guid tripId, string title)
    {
        var id = Guid.NewGuid();
        await using var connection = new NpgsqlConnection(_fixture.ConnectionString);
        await connection.OpenAsync();
        await connection.ExecuteAsync(
            """
            INSERT INTO trip_legs (
                trip_leg_id, trip_id, owner_user_id, title, start_at, start_local, start_time_zone_id,
                end_local, end_time_zone_id, sort_order)
            VALUES (@Id, @TripId, @Owner, @Title, now(), now() AT TIME ZONE 'UTC', 'UTC',
                now() AT TIME ZONE 'UTC', 'UTC', 0)
            """,
            new { Id = id, TripId = tripId, Owner = owner, Title = title });
        return id;
    }

    private async Task InsertLegUpdateAsync(Guid tripId, string owner, Guid subjectId, string title)
    {
        await using var connection = new NpgsqlConnection(_fixture.ConnectionString);
        await connection.OpenAsync();
        await connection.ExecuteAsync(
            """
            INSERT INTO trip_updates (
                trip_update_id, trip_id, category, operation, subject_type, subject_id, subject_title,
                message, actor_user_id, workflow_source, recorded_at_utc)
            VALUES (@Id, @TripId, 'leg', 'leg.deleted', 'leg', @SubjectId, @Title,
                'Deleted leg: ' || @Title, @Owner, 'application', now())
            """,
            new { Id = Guid.NewGuid(), TripId = tripId, SubjectId = subjectId, Title = title, Owner = owner });
    }

    private async Task DeleteLegAsync(Guid legId, Guid tripId, string owner)
    {
        await using var connection = new NpgsqlConnection(_fixture.ConnectionString);
        await connection.OpenAsync();
        await connection.ExecuteAsync(
            "DELETE FROM trip_legs WHERE trip_leg_id = @LegId AND trip_id = @TripId AND owner_user_id = @Owner",
            new { LegId = legId, TripId = tripId, Owner = owner });
    }

    private static string NewUser(string prefix) => $"{prefix}-{Guid.NewGuid():N}";
}
