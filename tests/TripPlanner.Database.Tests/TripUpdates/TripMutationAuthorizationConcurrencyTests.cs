using TripPlanner.Contracts.Trips;
using TripPlanner.Contracts.TripItems;
using TripPlanner.Contracts.TripUpdates;
using TripPlanner.Database.Sql;
using TripPlanner.Database.Tests.Infrastructure;
using TripPlanner.Database.TripItems;
using TripPlanner.Database.TripSharing;
using TripPlanner.Database.TripUpdates;
using TripPlanner.Database.Trips;

namespace TripPlanner.Database.Tests.TripUpdates;

[Trait("Category", "DatabaseIntegration")]
[Collection(SharedPostgres.Name)]
public sealed class TripMutationAuthorizationConcurrencyTests(PostgresFixture fixture)
{
    [Fact]
    public async Task ShareRevocationSerializesWithCollaboratorWriteAndDeniesSubsequentRetries()
    {
        var factory = new StubConnectionFactory(fixture.ConnectionString);
        var sql = new SqlFileProvider();
        var trips = new TripCommandRepository(factory, sql);
        var shares = new TripSharingRepository(factory, sql);
        var items = new TripItemRepository(factory, sql);
        var updates = new TripUpdateRepository(factory, sql);
        var owner = $"lock-owner-{Guid.NewGuid():N}";
        var collaborator = $"lock-collaborator-{Guid.NewGuid():N}";
        var ownerActor = new TripUpdateActorContext(owner, null, "Owner");
        var collaboratorActor = new TripUpdateActorContext(collaborator, $"{collaborator}@example.test", "Collaborator");
        var tripId = await trips.InsertAsync(
            owner,
            new CreateTripRequest("Locking", null, new DateOnly(2027, 2, 1), new DateOnly(2027, 2, 10)),
            DateTimeOffset.UtcNow,
            default,
            ownerActor);
        await shares.UpsertShareAsync(
            owner,
            tripId,
            new UpsertTripShareRequest(collaborator, "Collaborator", collaboratorActor.CallerEmail, TripAccessLevel.Collaborator),
            DateTimeOffset.UtcNow,
            default,
            ownerActor);

        var start = new DateTime(2027, 2, 3, 9, 0, 0);
        var itemRequest = new CreateTrackedItemRequest(
            null, "activity", "Allowed only before revoke", null, start, "UTC", null, null, "blue", null, null);
        var revoke = shares.DeleteShareAsync(owner, tripId, collaborator, default, ownerActor, DateTimeOffset.UtcNow);
        var write = items.CreateTrackedItemAsync(
            owner, tripId, itemRequest, DateTimeOffset.UtcNow, default, collaboratorActor);
        await Task.WhenAll(revoke, write);

        Assert.Equal(1, await revoke);
        var createdItem = await write;
        var itemCount = (await items.GetTrackedItemsAsync(owner, tripId, default)).Count;
        Assert.Equal(createdItem.HasValue ? 1 : 0, itemCount);
        var page = await updates.GetPageAsync(owner, tripId, owner, null, 50, null, default);
        Assert.Equal(1, page.Items.Count(entry => entry.Operation == "share.removed"));
        Assert.Equal(createdItem.HasValue ? 1 : 0, page.Items.Count(entry =>
            entry.Operation == "item.created" && entry.ActorDisplayName == "Collaborator"));

        Assert.Null(await items.CreateTrackedItemAsync(
            owner, tripId, itemRequest with { Title = "Retry after revoke" }, DateTimeOffset.UtcNow, default, collaboratorActor));
        var note = await updates.AddNoteAsync(
            owner, tripId, collaboratorActor, Guid.NewGuid(), "Must be denied after revocation.",
            DateTimeOffset.UtcNow, default);
        Assert.Equal(TripUpdateNoteStatus.NotFoundOrDenied, note.Status);
        Assert.Equal(0, (await trips.UpdateAsync(
            owner,
            tripId,
            new UpdateTripRequest("Denied update", null, new DateOnly(2027, 2, 1), new DateOnly(2027, 2, 10)),
            default,
            collaboratorActor)).AffectedRows);
    }
}
