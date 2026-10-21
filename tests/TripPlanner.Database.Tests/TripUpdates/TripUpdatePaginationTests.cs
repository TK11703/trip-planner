using TripPlanner.Contracts.Trips;
using TripPlanner.Contracts.TripUpdates;
using TripPlanner.Database.Sql;
using TripPlanner.Database.Tests.Infrastructure;
using TripPlanner.Database.TripUpdates;
using TripPlanner.Database.Trips;

namespace TripPlanner.Database.Tests.TripUpdates;

[Trait("Category", "DatabaseIntegration")]
[Collection(SharedPostgres.Name)]
public sealed class TripUpdatePaginationTests
{
    private readonly TripUpdateRepository _updates;
    private readonly TripCommandRepository _trips;

    public TripUpdatePaginationTests(PostgresFixture fixture)
    {
        var factory = new StubConnectionFactory(fixture.ConnectionString);
        var sql = new SqlFileProvider();
        _updates = new TripUpdateRepository(factory, sql);
        _trips = new TripCommandRepository(factory, sql);
    }

    [Fact]
    public async Task MoreThanOneHundredEntriesHaveStableCompleteKeysetTraversal()
    {
        var owner = $"owner-{Guid.NewGuid():N}";
        var tripId = await _trips.InsertAsync(
            owner,
            new CreateTripRequest("Pagination test", null, new DateOnly(2026, 7, 10), new DateOnly(2026, 7, 20)),
            DateTimeOffset.UtcNow,
            default);
        var actor = new TripUpdateActorContext(owner, null, "Owner");
        var sameInstant = DateTimeOffset.UtcNow;
        for (var i = 0; i < 105; i++)
        {
            var inserted = await _updates.AddNoteAsync(
                owner,
                tripId,
                actor,
                Guid.NewGuid(),
                $"Entry {i}",
                sameInstant,
                default);
            Assert.Equal(TripUpdateNoteStatus.Created, inserted.Status);
        }

        var first = await _updates.GetPageAsync(owner, tripId, owner, null, 100, null, default);
        Assert.True(first.IsAuthorized);
        Assert.True(first.HasMore);
        Assert.Equal(100, first.Items.Count);
        Assert.Equal(
            first.Items.Select(item => item.TripUpdateId),
            (await _updates.GetPageAsync(owner, tripId, owner, null, 100, null, default)).Items.Select(item => item.TripUpdateId));
        var cursor = new TripUpdateCursor(tripId, first.Items[^1].RecordedAtUtc, first.Items[^1].TripUpdateId);

        // A newer entry committed between page requests must not shift or duplicate the older page.
        var concurrent = await _updates.AddNoteAsync(
            owner,
            tripId,
            actor,
            Guid.NewGuid(),
            "Inserted between pages",
            sameInstant.AddSeconds(1),
            default);
        Assert.Equal(TripUpdateNoteStatus.Created, concurrent.Status);

        var second = await _updates.GetPageAsync(owner, tripId, owner, null, 100, cursor, default);
        Assert.False(second.HasMore);
        Assert.Equal(6, second.Items.Count); // Five remaining notes plus the trip-created audit entry.
        Assert.DoesNotContain(concurrent.Entry!.TripUpdateId, first.Items.Concat(second.Items).Select(item => item.TripUpdateId));
        Assert.Empty(first.Items.Select(item => item.TripUpdateId).Intersect(second.Items.Select(item => item.TripUpdateId)));
        Assert.Equal(106, first.Items.Concat(second.Items).Select(item => item.TripUpdateId).Distinct().Count());
    }

    [Fact]
    public async Task CursorFromAnotherTripIsRejectedBeforeQuery()
    {
        var owner = $"owner-{Guid.NewGuid():N}";
        var firstTrip = await _trips.InsertAsync(
            owner,
            new CreateTripRequest("First", null, new DateOnly(2026, 7, 10), new DateOnly(2026, 7, 20)),
            DateTimeOffset.UtcNow,
            default);
        var secondTrip = await _trips.InsertAsync(
            owner,
            new CreateTripRequest("Second", null, new DateOnly(2026, 8, 10), new DateOnly(2026, 8, 20)),
            DateTimeOffset.UtcNow,
            default);

        await Assert.ThrowsAsync<ArgumentException>(() => _updates.GetPageAsync(
            owner,
            secondTrip,
            owner,
            null,
            50,
            new TripUpdateCursor(firstTrip, DateTimeOffset.UtcNow, Guid.NewGuid()),
            default));
    }
}
