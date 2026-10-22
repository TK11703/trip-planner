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
public sealed class TripActivityRepositoryTests(PostgresFixture fixture)
{
    [Fact]
    public async Task TripCreateAndActualMetadataChangeAppendOnceAndDeleteCascadesHistory()
    {
        var factory = new StubConnectionFactory(fixture.ConnectionString);
        var sql = new SqlFileProvider();
        var trips = new TripCommandRepository(factory, sql);
        var updates = new TripUpdateRepository(factory, sql);
        var owner = $"trip-activity-{Guid.NewGuid():N}";
        var actor = new TripUpdateActorContext(owner, null, "Trip Owner");
        var now = DateTimeOffset.UtcNow;
        var create = new CreateTripRequest("Initial trip", "Initial description",
            new DateOnly(2026, 7, 10), new DateOnly(2026, 7, 20));

        var tripId = await trips.InsertAsync(owner, create, now, default, actor);
        var created = await updates.GetPageAsync(owner, tripId, owner, null, 50, null, default);
        var createdEntry = Assert.Single(created.Items);
        Assert.Equal("audit", createdEntry.Category);
        Assert.Equal("trip.created", createdEntry.Operation);
        Assert.Equal("Trip Owner", createdEntry.ActorDisplayName);
        Assert.InRange((now - createdEntry.RecordedAtUtc).Duration(), TimeSpan.Zero, TimeSpan.FromMicroseconds(2));

        var changed = new UpdateTripRequest("Renamed trip", "Updated description",
            new DateOnly(2026, 7, 11), new DateOnly(2026, 7, 21));
        var updateTime = now.AddMinutes(1);
        Assert.Equal(1, (await trips.UpdateAsync(owner, tripId, changed, default, actor, updateTime)).AffectedRows);
        Assert.Equal(1, (await trips.UpdateAsync(owner, tripId, changed, default, actor, updateTime.AddMinutes(1))).AffectedRows);
        var afterChanges = await updates.GetPageAsync(owner, tripId, owner, null, 50, null, default);
        Assert.Equal(2, afterChanges.Items.Count);
        var updateEntry = afterChanges.Items[0];
        Assert.Equal("trip.updated", updateEntry.Operation);
        Assert.Equal("Trip Owner", updateEntry.ActorDisplayName);
        Assert.InRange((updateTime - updateEntry.RecordedAtUtc).Duration(), TimeSpan.Zero, TimeSpan.FromMicroseconds(2));

        Assert.Equal(1, await trips.DeleteAsync(owner, tripId, default));
        var afterDelete = await updates.GetPageAsync(owner, tripId, owner, null, 50, null, default);
        Assert.False(afterDelete.IsAuthorized);
        Assert.Empty(afterDelete.Items);
    }

    [Fact]
    public async Task ActivityAppendFailureRollsBackTripMetadataMutation()
    {
        var factory = new StubConnectionFactory(fixture.ConnectionString);
        var sql = new SqlFileProvider();
        var trips = new TripCommandRepository(factory, sql);
        var updates = new TripUpdateRepository(factory, sql);
        var owner = $"trip-rollback-{Guid.NewGuid():N}";
        var tripId = await trips.InsertAsync(
            owner,
            new CreateTripRequest("Original", null, new DateOnly(2026, 7, 10), new DateOnly(2026, 7, 20)),
            DateTimeOffset.UtcNow,
            default);
        var invalidActor = new TripUpdateActorContext(
            owner,
            null,
            "Owner",
            (TripUpdateWorkflowSource)int.MaxValue);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => trips.UpdateAsync(
            owner,
            tripId,
            new UpdateTripRequest("Should roll back", null, new DateOnly(2026, 7, 11), new DateOnly(2026, 7, 21)),
            default,
            invalidActor));

        await using var connection = await factory.CreateOpenConnectionAsync(default);
        var name = await connection.QuerySingleAsync<string>(
            "SELECT name FROM trips WHERE trip_id = @TripId",
            new { TripId = tripId });
        Assert.Equal("Original", name);
        var page = await updates.GetPageAsync(owner, tripId, owner, null, 50, null, default);
        Assert.Single(page.Items);
        Assert.Equal("trip.created", page.Items[0].Operation);
    }

    [Fact]
    public async Task ActivityWriterSuppressesEmailAndAccountIdDisplayNames()
    {
        var factory = new StubConnectionFactory(fixture.ConnectionString);
        var sql = new SqlFileProvider();
        var trips = new TripCommandRepository(factory, sql);
        var updates = new TripUpdateRepository(factory, sql);
        var owner = Guid.NewGuid().ToString();
        var actorId = owner;
        var email = $"{owner}@example.test";

        var emailTripId = await trips.InsertAsync(
            owner,
            new CreateTripRequest("Email display", null, new DateOnly(2026, 7, 10), new DateOnly(2026, 7, 20)),
            DateTimeOffset.UtcNow,
            default,
            new TripUpdateActorContext(actorId, email, email));
        var idTripId = await trips.InsertAsync(
            owner,
            new CreateTripRequest("Id display", null, new DateOnly(2026, 7, 10), new DateOnly(2026, 7, 20)),
            DateTimeOffset.UtcNow,
            default,
            new TripUpdateActorContext(actorId, email, actorId));

        var emailPage = await updates.GetPageAsync(owner, emailTripId, actorId, email, 50, null, default);
        var idPage = await updates.GetPageAsync(owner, idTripId, actorId, email, 50, null, default);
        Assert.Null(Assert.Single(emailPage.Items).ActorDisplayName);
        Assert.Null(Assert.Single(idPage.Items).ActorDisplayName);
    }
}
