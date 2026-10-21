using TripPlanner.Contracts.TripItems;
using TripPlanner.Contracts.Trips;
using TripPlanner.Contracts.TripUpdates;
using TripPlanner.Database.Sql;
using TripPlanner.Database.Tests.Infrastructure;
using TripPlanner.Database.TripItems;
using TripPlanner.Database.TripUpdates;
using TripPlanner.Database.Trips;

namespace TripPlanner.Database.Tests.TripUpdates;

[Trait("Category", "DatabaseIntegration")]
[Collection(SharedPostgres.Name)]
public sealed class ItineraryActivityRepositoryTests(PostgresFixture fixture)
{
    [Fact]
    public async Task LegAndItemChangesAppendOnceAndRetainSafeSnapshotsAfterDeletion()
    {
        var factory = new StubConnectionFactory(fixture.ConnectionString);
        var sql = new SqlFileProvider();
        var trips = new TripCommandRepository(factory, sql);
        var itinerary = new TripItemRepository(factory, sql);
        var updates = new TripUpdateRepository(factory, sql);
        var owner = $"itinerary-activity-{Guid.NewGuid():N}";
        var actor = new TripUpdateActorContext(owner, null, "Trip Owner");
        var tripId = await trips.InsertAsync(
            owner,
            new CreateTripRequest("Itinerary activity", null, new DateOnly(2026, 8, 10), new DateOnly(2026, 8, 20)),
            DateTimeOffset.UtcNow,
            default,
            actor);
        var start = new DateTime(2026, 8, 12, 9, 0, 0);
        var end = start.AddHours(2);
        var leg = new CreateTripLegRequest("City stay", null, null, start, "UTC", end, "UTC", null, "stay");
        var legId = await itinerary.CreateLegAsync(owner, tripId, leg, DateTimeOffset.UtcNow, default, actor);
        Assert.NotNull(legId);

        var unchangedLeg = new UpdateTripLegRequest("City stay", null, null, start, "UTC", end, "UTC", null, "stay");
        Assert.Equal(1, await itinerary.UpdateLegAsync(owner, tripId, legId.Value, unchangedLeg, default, actor));
        var updatedLeg = unchangedLeg with { Title = "Old Town stay" };
        Assert.Equal(1, await itinerary.UpdateLegAsync(owner, tripId, legId.Value, updatedLeg, default, actor));

        var item = new CreateTrackedItemRequest(
            legId, "activity", "Museum visit", "Old Town", start, "UTC", end, "UTC", "blue", null, "Private note");
        var itemId = await itinerary.CreateTrackedItemAsync(owner, tripId, item, DateTimeOffset.UtcNow, default, actor);
        Assert.NotNull(itemId);
        var unchangedItem = new UpdateTrackedItemRequest(
            legId, "activity", "Museum visit", "Old Town", start, "UTC", end, "UTC", "blue", null, "Private note");
        Assert.Equal(1, await itinerary.UpdateTrackedItemAsync(owner, tripId, itemId.Value, unchangedItem, default, actor));
        var updatedItem = unchangedItem with { Title = "Art museum" };
        Assert.Equal(1, await itinerary.UpdateTrackedItemAsync(owner, tripId, itemId.Value, updatedItem, default, actor));
        Assert.Equal(1, await itinerary.DeleteTrackedItemAsync(owner, tripId, itemId.Value, default, actor));
        Assert.Equal(1, await itinerary.DeleteLegAsync(owner, tripId, legId.Value, default, actor));

        var page = await updates.GetPageAsync(owner, tripId, owner, null, 50, null, default);
        Assert.Equal(
            new[] { "leg.deleted", "item.deleted", "item.updated", "item.created", "leg.updated", "leg.created", "trip.created" },
            page.Items.Select(entry => entry.Operation));
        var deletedLeg = page.Items.Single(entry => entry.Operation == "leg.deleted");
        var deletedItem = page.Items.Single(entry => entry.Operation == "item.deleted");
        Assert.Equal("Old Town stay", deletedLeg.SubjectTitle);
        Assert.Equal("Art museum", deletedItem.SubjectTitle);
        Assert.False(deletedLeg.SubjectAvailable);
        Assert.False(deletedItem.SubjectAvailable);
        Assert.All(page.Items.Where(entry => entry.Category is "leg" or "item"), entry =>
        {
            Assert.DoesNotContain("Private note", entry.Message, StringComparison.Ordinal);
            Assert.Equal("Trip Owner", entry.ActorDisplayName);
        });
    }

    [Fact]
    public async Task EligibilityOrActivityFailureLeavesNoItemOrOrphanActivity()
    {
        var factory = new StubConnectionFactory(fixture.ConnectionString);
        var sql = new SqlFileProvider();
        var trips = new TripCommandRepository(factory, sql);
        var itinerary = new TripItemRepository(factory, sql);
        var updates = new TripUpdateRepository(factory, sql);
        var owner = $"itinerary-rollback-{Guid.NewGuid():N}";
        var tripId = await trips.InsertAsync(
            owner,
            new CreateTripRequest("Eligibility", null, new DateOnly(2026, 8, 10), new DateOnly(2026, 8, 20)),
            DateTimeOffset.UtcNow,
            default);
        var actor = new TripUpdateActorContext(owner, null, "Owner");
        var start = new DateTime(2026, 8, 12, 9, 0, 0);
        var legId = await itinerary.CreateLegAsync(
            owner,
            tripId,
            new CreateTripLegRequest("Flight", "AAA", "BBB", start, "UTC", start.AddHours(2), "UTC", null,
                "travel", "flight"),
            DateTimeOffset.UtcNow,
            default,
            actor);
        Assert.NotNull(legId);
        var before = await updates.GetPageAsync(owner, tripId, owner, null, 50, null, default);

        await Assert.ThrowsAsync<TripLegItemEligibilityException>(() => itinerary.CreateTrackedItemAsync(
            owner,
            tripId,
            new CreateTrackedItemRequest(legId, "activity", "Should fail", null, start, "UTC", null, null, "blue", null, null),
            DateTimeOffset.UtcNow,
            default,
            actor));

        var invalidActor = new TripUpdateActorContext(owner, null, "Owner", (TripUpdateWorkflowSource)int.MaxValue);
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => itinerary.CreateTrackedItemAsync(
            owner,
            tripId,
            new CreateTrackedItemRequest(null, "activity", "Rollback item", null, start, "UTC", null, null, "blue", null, null),
            DateTimeOffset.UtcNow,
            default,
            invalidActor));

        Assert.Empty(await itinerary.GetTrackedItemsAsync(owner, tripId, default));
        var after = await updates.GetPageAsync(owner, tripId, owner, null, 50, null, default);
        Assert.Equal(before.Items.Select(entry => entry.TripUpdateId), after.Items.Select(entry => entry.TripUpdateId));
    }
}
