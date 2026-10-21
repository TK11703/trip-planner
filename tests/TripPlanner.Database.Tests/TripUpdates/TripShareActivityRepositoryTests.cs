using TripPlanner.Contracts.Trips;
using TripPlanner.Contracts.TripUpdates;
using TripPlanner.Database.Sql;
using TripPlanner.Database.Tests.Infrastructure;
using TripPlanner.Database.TripSharing;
using TripPlanner.Database.TripUpdates;
using TripPlanner.Database.Trips;

namespace TripPlanner.Database.Tests.TripUpdates;

[Trait("Category", "DatabaseIntegration")]
[Collection(SharedPostgres.Name)]
public sealed class TripShareActivityRepositoryTests(PostgresFixture fixture)
{
    [Fact]
    public async Task ShareCreateProfileChangeAccessChangeAndRemovalAppendSafeAtomicActivityOnlyForChanges()
    {
        var factory = new StubConnectionFactory(fixture.ConnectionString);
        var sql = new SqlFileProvider();
        var trips = new TripCommandRepository(factory, sql);
        var shares = new TripSharingRepository(factory, sql);
        var updates = new TripUpdateRepository(factory, sql);
        var owner = $"share-owner-{Guid.NewGuid():N}";
        var memberId = $"share-member-{Guid.NewGuid():N}";
        var memberEmail = $"{memberId}@example.test";
        var actor = new TripUpdateActorContext(owner, null, "Trip Owner");
        var tripId = await trips.InsertAsync(
            owner,
            new CreateTripRequest("Shared getaway", null, new DateOnly(2026, 8, 10), new DateOnly(2026, 8, 20)),
            DateTimeOffset.UtcNow,
            default,
            actor);

        var request = new UpsertTripShareRequest(memberId, "Traveler Name", memberEmail, TripAccessLevel.Viewer);
        Assert.NotNull(await shares.UpsertShareAsync(owner, tripId, request, DateTimeOffset.UtcNow, default, actor));
        Assert.NotNull(await shares.UpsertShareAsync(owner, tripId, request, DateTimeOffset.UtcNow.AddMinutes(1), default, actor));
        var profileUpdate = request with { DisplayName = "Updated Traveler Name" };
        Assert.NotNull(await shares.UpsertShareAsync(owner, tripId, profileUpdate, DateTimeOffset.UtcNow.AddMinutes(2), default, actor));
        Assert.NotNull(await shares.UpsertShareAsync(owner, tripId, profileUpdate, DateTimeOffset.UtcNow.AddMinutes(3), default, actor));
        Assert.NotNull(await shares.UpdateAccessAsync(
            owner, tripId, memberId, TripAccessLevel.Collaborator, DateTimeOffset.UtcNow.AddMinutes(4), default, actor));
        Assert.NotNull(await shares.UpdateAccessAsync(
            owner, tripId, memberId, TripAccessLevel.Collaborator, DateTimeOffset.UtcNow.AddMinutes(5), default, actor));
        Assert.Equal(1, await shares.DeleteShareAsync(owner, tripId, memberId, default, actor, DateTimeOffset.UtcNow.AddMinutes(6)));
        Assert.Equal(0, await shares.DeleteShareAsync(owner, tripId, memberId, default, actor, DateTimeOffset.UtcNow.AddMinutes(7)));

        var page = await updates.GetPageAsync(owner, tripId, owner, null, 50, null, default);
        var shareEntries = page.Items.Where(entry => entry.Category == "share").ToArray();
        Assert.Equal(new[] { "share.removed", "share.updated", "share.updated", "share.added" }, shareEntries.Select(entry => entry.Operation));
        Assert.All(shareEntries, entry =>
        {
            Assert.Equal(tripId, entry.SubjectId);
            Assert.DoesNotContain(memberId, entry.SubjectTitle, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(memberEmail, entry.Message, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(memberEmail, entry.SubjectTitle, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(memberId, entry.Message, StringComparison.OrdinalIgnoreCase);
        });
    }

    [Fact]
    public async Task ShareActivityFailureRollsBackTheShareMutation()
    {
        var factory = new StubConnectionFactory(fixture.ConnectionString);
        var sql = new SqlFileProvider();
        var trips = new TripCommandRepository(factory, sql);
        var shares = new TripSharingRepository(factory, sql);
        var owner = $"share-rollback-{Guid.NewGuid():N}";
        var tripId = await trips.InsertAsync(
            owner,
            new CreateTripRequest("Rollback share", null, new DateOnly(2026, 8, 10), new DateOnly(2026, 8, 20)),
            DateTimeOffset.UtcNow,
            default);
        var invalidActor = new TripUpdateActorContext(owner, null, "Owner", (TripUpdateWorkflowSource)int.MaxValue);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => shares.UpsertShareAsync(
            owner,
            tripId,
            new UpsertTripShareRequest("member", "Traveler", "member@example.test", TripAccessLevel.Viewer),
            DateTimeOffset.UtcNow,
            default,
            invalidActor));

        Assert.DoesNotContain(
            await shares.GetSharesAsync(tripId, default),
            member => member.UserId == "member");
    }
}
