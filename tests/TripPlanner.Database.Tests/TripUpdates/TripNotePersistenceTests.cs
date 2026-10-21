using Dapper;
using TripPlanner.Contracts.Trips;
using TripPlanner.Contracts.TripUpdates;
using TripPlanner.Database.Sql;
using TripPlanner.Database.Tests.Infrastructure;
using TripPlanner.Database.TripUpdates;
using TripPlanner.Database.Trips;

namespace TripPlanner.Database.Tests.TripUpdates;

[Trait("Category", "DatabaseIntegration")]
[Collection(SharedPostgres.Name)]
public sealed class TripNotePersistenceTests
{
    private readonly PostgresFixture _fixture;
    private readonly TripUpdateRepository _updates;
    private readonly TripCommandRepository _trips;

    public TripNotePersistenceTests(PostgresFixture fixture)
    {
        _fixture = fixture;
        var factory = new StubConnectionFactory(fixture.ConnectionString);
        var sql = new SqlFileProvider();
        _updates = new TripUpdateRepository(factory, sql);
        _trips = new TripCommandRepository(factory, sql);
    }

    [Fact]
    public async Task NoteRetryIsIdempotentAndNeverChangesItineraryOrTripMetadata()
    {
        var owner = $"owner-{Guid.NewGuid():N}";
        var tripId = await _trips.InsertAsync(
            owner,
            new CreateTripRequest("Original trip", "Description", new DateOnly(2026, 7, 10), new DateOnly(2026, 7, 20)),
            DateTimeOffset.UtcNow,
            default);
        var requestId = Guid.NewGuid();
        var actor = new TripUpdateActorContext(owner, null, "Trip Owner");
        var before = await ReadTripAsync(tripId);

        var created = await _updates.AddNoteAsync(owner, tripId, actor, requestId, "Meet at the lobby.", DateTimeOffset.UtcNow, default);
        var retry = await _updates.AddNoteAsync(owner, tripId, actor, requestId, "Meet at the lobby.", DateTimeOffset.UtcNow.AddMinutes(2), default);
        var conflict = await _updates.AddNoteAsync(owner, tripId, actor, requestId, "Meet at the station.", DateTimeOffset.UtcNow, default);
        var after = await ReadTripAsync(tripId);

        Assert.Equal(TripUpdateNoteStatus.Created, created.Status);
        Assert.Equal(TripUpdateNoteStatus.Existing, retry.Status);
        Assert.Equal(created.Entry!.TripUpdateId, retry.Entry!.TripUpdateId);
        Assert.Equal(created.Entry.RecordedAtUtc, retry.Entry!.RecordedAtUtc);
        Assert.Equal(TripUpdateNoteStatus.Conflict, conflict.Status);
        Assert.Equal(before, after);
        Assert.Equal("Trip Owner", created.Entry.ActorDisplayName);
        Assert.Equal("Meet at the lobby.", created.Entry.Message);
        Assert.Equal(TimeSpan.Zero, created.Entry.RecordedAtUtc.Offset);
        await using var connection = new Npgsql.NpgsqlConnection(_fixture.ConnectionString);
        await connection.OpenAsync();
        Assert.Equal(1, await connection.ExecuteScalarAsync<int>(
            "SELECT count(*) FROM trip_updates WHERE trip_id = @TripId AND client_request_id = @RequestId",
            new { TripId = tripId, RequestId = requestId }));
    }

    private async Task<TripSnapshot> ReadTripAsync(Guid tripId)
    {
        await using var connection = new Npgsql.NpgsqlConnection(_fixture.ConnectionString);
        await connection.OpenAsync();
        return await connection.QuerySingleAsync<TripSnapshot>(
            "SELECT name AS \"Name\", description AS \"Description\", start_date AS \"StartDate\", end_date AS \"EndDate\" FROM trips WHERE trip_id = @TripId",
            new { TripId = tripId });
    }

    private sealed record TripSnapshot(string Name, string? Description, DateOnly StartDate, DateOnly EndDate);
}
