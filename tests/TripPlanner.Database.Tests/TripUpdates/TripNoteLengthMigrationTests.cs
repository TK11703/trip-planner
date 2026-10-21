using Dapper;
using Npgsql;
using TripPlanner.Database.Connections;
using TripPlanner.Database.Initialization;
using TripPlanner.Database.Sql;
using TripPlanner.Database.Tests.Infrastructure;

namespace TripPlanner.Database.Tests.TripUpdates;

[Trait("Category", "DatabaseIntegration")]
public sealed class TripNoteLengthMigrationTests(MigrationFixture fixture) : IClassFixture<MigrationFixture>
{
    private const string OriginalMigration = "026_trip_updates.sql";
    private const string LimitMigration = "027_trip_note_length.sql";
    private const string OriginalChecksum = "6e98297e91900e592af8c45f15c16aed967f114824488b2b9d611eb26f64244a";

    [Fact]
    public async Task UpgradePreservesAppliedChecksumAndLongHistoricalNotes()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var sql = new SqlFileProvider();
        Assert.Equal(OriginalChecksum, MigrationLedger.ComputeChecksum(sql.Get($"Schema/{OriginalMigration}")));
        var originalScripts = new StubSqlFileProvider();
        foreach (var (name, body) in sql.GetAllInDirectory("Schema")
            .TakeWhile(script => script.Name != LimitMigration))
        {
            originalScripts.AddSchemaScript(name, body);
        }

        var initializer = new DatabaseInitializer();
        await initializer.InitializeAsync(BuildServices(connectionString, originalScripts), "before-note-limit");
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        var tripId = await SeedTripAsync(connection);
        var historicalMessage = new string('h', 4_000);
        await InsertNoteAsync(connection, tripId, historicalMessage);

        await initializer.InitializeAsync(BuildServices(connectionString, sql), "note-limit");
        await initializer.InitializeAsync(BuildServices(connectionString, sql), "restart");

        Assert.Equal(historicalMessage, await connection.QuerySingleAsync<string>(
            "SELECT message FROM trip_updates WHERE trip_id = @TripId", new { TripId = tripId }));
        Assert.Equal(OriginalChecksum, await connection.QuerySingleAsync<string>(
            "SELECT checksum FROM schema_migrations WHERE migration_id = @MigrationId",
            new { MigrationId = OriginalMigration }));
        Assert.Equal("before-note-limit", await connection.QuerySingleAsync<string>(
            "SELECT release_id FROM schema_migrations WHERE migration_id = @MigrationId",
            new { MigrationId = OriginalMigration }));
        Assert.Equal("note-limit", await connection.QuerySingleAsync<string>(
            "SELECT release_id FROM schema_migrations WHERE migration_id = @MigrationId",
            new { MigrationId = LimitMigration }));
        await AssertNewNoteLimitAsync(connection, tripId);
    }

    [Fact]
    public async Task FreshDatabaseEnforcesNewNoteLimit()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        await new DatabaseInitializer().InitializeAsync(
            BuildServices(connectionString, new SqlFileProvider()), "fresh-install");

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        var tripId = await SeedTripAsync(connection);

        await AssertNewNoteLimitAsync(connection, tripId);
        Assert.Equal(1, await connection.ExecuteAsync(
            """
            INSERT INTO trip_updates (
                trip_update_id, trip_id, category, operation, subject_type, subject_id, subject_title,
                message, actor_user_id, workflow_source, recorded_at_utc)
            VALUES (@Id, @TripId, 'audit', 'trip.updated', 'trip', @TripId, 'Trip',
                @Message, 'note-limit-owner', 'application', now())
            """,
            new { Id = Guid.NewGuid(), TripId = tripId, Message = new string('a', 501) }));
    }

    private static IServiceProvider BuildServices(string connectionString, ISqlFileProvider sql) =>
        new StubServiceProvider(
            (typeof(IPostgresConnectionFactory), new StubConnectionFactory(connectionString)),
            (typeof(ISqlFileProvider), sql));

    private static async Task<Guid> SeedTripAsync(NpgsqlConnection connection)
    {
        var tripId = Guid.NewGuid();
        await connection.ExecuteAsync(
            """
            INSERT INTO trips (trip_id, owner_user_id, name, start_date, end_date)
            VALUES (@TripId, 'note-limit-owner', 'Note limit migration', DATE '2026-07-10', DATE '2026-07-20')
            """,
            new { TripId = tripId });
        return tripId;
    }

    private static async Task AssertNewNoteLimitAsync(NpgsqlConnection connection, Guid tripId)
    {
        Assert.Equal(1, await InsertNoteAsync(connection, tripId, new string('n', 500)));
        var failure = await Assert.ThrowsAsync<PostgresException>(() =>
            InsertNoteAsync(connection, tripId, new string('n', 501)));
        Assert.Equal(PostgresErrorCodes.CheckViolation, failure.SqlState);
        Assert.Equal("trip_updates_note_message_length_chk", failure.ConstraintName);
    }

    private static Task<int> InsertNoteAsync(NpgsqlConnection connection, Guid tripId, string message) =>
        connection.ExecuteAsync(
            """
            INSERT INTO trip_updates (
                trip_update_id, trip_id, category, operation, subject_type, subject_id, subject_title,
                message, actor_user_id, workflow_source, recorded_at_utc, client_request_id)
            VALUES (@Id, @TripId, 'note', 'note.added', 'trip', @TripId, 'Trip',
                @Message, 'note-limit-owner', 'application', now(), @RequestId)
            """,
            new { Id = Guid.NewGuid(), TripId = tripId, Message = message, RequestId = Guid.NewGuid() });
}
