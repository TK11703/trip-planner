using Dapper;
using Npgsql;
using TripPlanner.Contracts.TripItems;
using TripPlanner.Contracts.Trips;
using TripPlanner.Contracts.TripUpdates;
using TripPlanner.Database.EmailIngestion;
using TripPlanner.Database.Sql;
using TripPlanner.Database.Tests.Infrastructure;
using TripPlanner.Database.TripItems;
using TripPlanner.Database.TripUpdates;
using TripPlanner.Database.Trips;

namespace TripPlanner.Database.Tests.TripUpdates;

[Trait("Category", "DatabaseIntegration")]
[Collection(SharedPostgres.Name)]
public sealed class InboxPlannerActivityTests(PostgresFixture fixture)
{
    [Fact]
    public async Task ConfirmingItemAndLegDraftsAtomicallyStoresReferencesAndOneAttributedEntry()
    {
        var factory = new StubConnectionFactory(fixture.ConnectionString);
        var sql = new SqlFileProvider();
        var drafts = new ParsedItemDraftRepository(factory, sql);
        var trips = new TripCommandRepository(factory, sql);
        var items = new TripItemRepository(factory, sql);
        var updates = new TripUpdateRepository(factory, sql);
        var user = $"draft-confirm-{Guid.NewGuid():N}";
        var actor = new TripUpdateActorContext(user, null, "Planner User");
        var tripId = await trips.InsertAsync(
            user,
            new CreateTripRequest("Draft confirmations", null, new DateOnly(2026, 9, 10), new DateOnly(2026, 9, 20)),
            DateTimeOffset.UtcNow,
            default,
            actor);
        var itemDraft = await AddDraftAsync(factory, drafts, user, tripId, DraftOutcomes.Item, "Planner museum");
        var legDraft = await AddDraftAsync(factory, drafts, user, tripId, DraftOutcomes.Leg, "Planner flight");
        var start = new DateTime(2026, 9, 12, 9, 0, 0);
        var itemRequest = new CreateTrackedItemRequest(
            null, "activity", "Planner museum", "Downtown", start, "UTC", null, null, "blue", null, null);
        var legRequest = new CreateTripLegRequest(
            "Planner flight", "AAA", "BBB", start, "UTC", start.AddHours(2), "UTC", null, "travel", "flight");

        var itemResults = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ =>
            items.ConfirmTrackedItemFromDraftAsync(user, tripId, itemDraft.ParsedItemDraftId, itemRequest, actor, DateTimeOffset.UtcNow, default)));
        var itemResult = Assert.Single(itemResults.Where(result => result is { AlreadyConfirmed: false }));
        var itemRetry = Assert.Single(itemResults.Where(result => result is { AlreadyConfirmed: true }));
        Assert.Equal(itemResult!.EntityId, itemRetry!.EntityId);

        var legResult = await items.ConfirmLegFromDraftAsync(
            user, tripId, legDraft.ParsedItemDraftId, legRequest, actor, DateTimeOffset.UtcNow, default);
        Assert.NotNull(legResult);
        Assert.False(legResult.AlreadyConfirmed);
        var legRetry = await items.ConfirmLegFromDraftAsync(
            user, tripId, legDraft.ParsedItemDraftId, legRequest, actor, DateTimeOffset.UtcNow.AddMinutes(1), default);
        Assert.NotNull(legRetry);
        Assert.True(legRetry.AlreadyConfirmed);
        Assert.Equal(legResult.EntityId, legRetry.EntityId);

        var acceptedItemDraft = await drafts.GetByIdAsync(itemDraft.ParsedItemDraftId, user);
        var acceptedLegDraft = await drafts.GetByIdAsync(legDraft.ParsedItemDraftId, user);
        Assert.Equal("confirmed", acceptedItemDraft!.ReviewStatus);
        Assert.Equal(itemResult.EntityId, acceptedItemDraft.TrackedItemId);
        Assert.Equal("confirmed", acceptedLegDraft!.ReviewStatus);
        Assert.Equal(legResult.EntityId, acceptedLegDraft.CreatedTripLegId);

        var page = await updates.GetPageAsync(user, tripId, user, null, 50, null, default);
        var inboxEntries = page.Items.Where(entry => entry.WorkflowSource == "inbox-planner").ToArray();
        Assert.Equal(2, inboxEntries.Length);
        Assert.Contains(inboxEntries, entry => entry.Operation == "item.created" && entry.SubjectId == itemResult.EntityId);
        Assert.Contains(inboxEntries, entry => entry.Operation == "leg.created" && entry.SubjectId == legResult.EntityId);
        Assert.All(inboxEntries, entry => Assert.Equal("Planner User", entry.ActorDisplayName));
    }

    [Fact]
    public async Task ActivityConstraintFailureRollsBackDraftResolutionAndCreatedEntity()
    {
        var factory = new StubConnectionFactory(fixture.ConnectionString);
        var sql = new SqlFileProvider();
        var drafts = new ParsedItemDraftRepository(factory, sql);
        var items = new TripItemRepository(factory, sql);
        var updates = new TripUpdateRepository(factory, sql);
        var user = new string('u', 201);
        var tripId = Guid.NewGuid();
        await using (var connection = await factory.CreateOpenConnectionAsync(default))
        {
            await connection.ExecuteAsync(
                """
                INSERT INTO trips (trip_id, owner_user_id, name, start_date, end_date)
                VALUES (@TripId, @User, 'Rollback test', DATE '2026-09-10', DATE '2026-09-20')
                """,
                new { TripId = tripId, User = user });
        }
        var draft = await AddDraftAsync(factory, drafts, user, tripId, DraftOutcomes.Item, "Must roll back");
        var actor = new TripUpdateActorContext(user, null, "Owner");
        var start = new DateTime(2026, 9, 12, 9, 0, 0);

        await Assert.ThrowsAsync<PostgresException>(() => items.ConfirmTrackedItemFromDraftAsync(
            user,
            tripId,
            draft.ParsedItemDraftId,
            new CreateTrackedItemRequest(null, "activity", "Must roll back", null, start, "UTC", null, null, "blue", null, null),
            actor,
            DateTimeOffset.UtcNow,
            default));

        var read = await drafts.GetByIdAsync(draft.ParsedItemDraftId, user);
        Assert.Equal("pending_review", read!.ReviewStatus);
        Assert.Null(read.TrackedItemId);
        Assert.Empty(await items.GetTrackedItemsAsync(user, tripId, default));
        var feed = await updates.GetPageAsync(user, tripId, user, null, 50, null, default);
        Assert.Empty(feed.Items);
    }

    private static async Task<ParsedItemDraftRecord> AddDraftAsync(
        StubConnectionFactory factory,
        ParsedItemDraftRepository drafts,
        string user,
        Guid tripId,
        string outcome,
        string title)
    {
        var inboxEmailId = Guid.NewGuid();
        await using (var connection = await factory.CreateOpenConnectionAsync(default))
        {
            await connection.ExecuteAsync(
                """
                INSERT INTO inbox_emails
                    (inbox_email_id, user_id, sender, subject, body_text, received_at, parse_status, dedupe_hash)
                VALUES
                    (@InboxEmailId, @User, 'sender@example.test', 'Booking', 'parsed content', now(), 'parsed', @DedupeHash)
                """,
                new { InboxEmailId = inboxEmailId, User = user, DedupeHash = Guid.NewGuid().ToString() });
        }
        return (await drafts.InsertAsync(new NewParsedItemDraft(
            inboxEmailId,
            user,
            tripId,
            null,
            "activity",
            title,
            null,
            new DateTime(2026, 9, 12, 9, 0, 0),
            "UTC",
            null,
            null,
            null,
            null,
            0.95,
            ProposedOutcome: outcome,
            Origin: outcome == DraftOutcomes.Leg ? "AAA" : null,
            Destination: outcome == DraftOutcomes.Leg ? "BBB" : null,
            TransportationMode: outcome == DraftOutcomes.Leg ? "flight" : null,
            LegKind: outcome == DraftOutcomes.Leg ? "travel" : null)))!;
    }
}
