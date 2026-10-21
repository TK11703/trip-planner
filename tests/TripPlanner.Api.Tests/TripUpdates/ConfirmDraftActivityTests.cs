using System.Net;
using System.Net.Http.Json;
using Dapper;
using TripPlanner.Api.Tests.Infrastructure;
using TripPlanner.Contracts.EmailIngestion;
using TripPlanner.Contracts.Trips;

namespace TripPlanner.Api.Tests.TripUpdates;

[Collection(PostgresApiFactory.ApiPostgresCollectionName)]
public sealed class ConfirmDraftActivityTests(PostgresApiFactory factory)
{
    [Theory]
    [InlineData("item")]
    [InlineData("leg")]
    public async Task ConcurrentConfirmationReturnsOriginalEntityAndExactlyOneInboxActivity(string outcome)
    {
        var userId = $"draft-api-{Guid.NewGuid():N}";
        var tripId = Guid.NewGuid();
        var draftId = Guid.NewGuid();
        var inboxEmailId = Guid.NewGuid();
        var start = new DateTime(2026, 9, 12, 9, 0, 0);
        await using (var connection = await factory.OpenAsync())
        {
            await connection.ExecuteAsync(
                """
                INSERT INTO trips (trip_id, owner_user_id, name, start_date, end_date)
                VALUES (@TripId, @UserId, 'Inbox activity test', DATE '2026-09-10', DATE '2026-09-20');

                INSERT INTO inbox_emails
                    (inbox_email_id, user_id, sender, subject, body_text, received_at, dedupe_hash, parse_status)
                VALUES
                    (@EmailId, @UserId, 'sender@example.test', 'Booking', 'Parsed body', now(), @DedupeHash, 'parsed');

                INSERT INTO parsed_item_drafts
                    (parsed_item_draft_id, inbox_email_id, user_id, trip_id, item_type, title,
                     start_local, start_timezone_id, end_local, end_timezone_id, confidence,
                     proposed_outcome, origin, destination, transportation_mode, travel_cost, leg_kind)
                VALUES
                    (@DraftId, @EmailId, @UserId, @TripId, 'activity', 'Planner entry',
                     @StartLocal, 'UTC', @EndLocal, 'UTC', 0.95,
                     @Outcome, 'AAA', 'BBB', 'flight', 250, 'travel')
                """,
                new
                {
                    TripId = tripId,
                    UserId = userId,
                    EmailId = inboxEmailId,
                    DedupeHash = Guid.NewGuid().ToString(),
                    DraftId = draftId,
                    StartLocal = start,
                    EndLocal = start.AddHours(2),
                    Outcome = outcome
                });
        }

        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.TestUserHeader, userId);
        client.DefaultRequestHeaders.Add(TestAuthHandler.TestNameHeader, "Inbox Actor");
        client.DefaultRequestHeaders.Add(TestAuthHandler.TestEmailHeader, $"{userId}@example.test");
        client.DefaultRequestHeaders.Add(TestAuthHandler.TestScopeHeader, "access_as_user");

        var responses = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ =>
            client.PostAsync($"/api/email-ingestion/drafts/{draftId}/confirm", content: null)));
        Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        var bodies = await Task.WhenAll(responses.Select(response =>
            response.Content.ReadFromJsonAsync<ConfirmParsedItemDraftResponse>()));
        Assert.All(bodies, body => Assert.NotNull(body));
        if (outcome == "item")
        {
            var entityIds = bodies.Select(body => body!.TrackedItemId).ToArray();
            Assert.NotNull(entityIds[0]);
            Assert.Equal(entityIds[0], entityIds[1]);
        }
        else
        {
            var entityIds = bodies.Select(body => body!.CreatedTripLegId).ToArray();
            Assert.NotNull(entityIds[0]);
            Assert.Equal(entityIds[0], entityIds[1]);
        }

        await using var verify = await factory.OpenAsync();
        var activity = await verify.QuerySingleAsync<ActivityRow>(
            """
            SELECT count(*) AS "Count",
                   min(actor_user_id) AS "ActorUserId",
                   min(actor_display_name) AS "ActorDisplayName",
                   min(workflow_source) AS "WorkflowSource"
            FROM trip_updates
            WHERE trip_id = @TripId AND workflow_source = 'inbox-planner'
            """,
            new { TripId = tripId });
        Assert.Equal(1, activity.Count);
        Assert.Equal(userId, activity.ActorUserId);
        Assert.Equal("Inbox Actor", activity.ActorDisplayName);
        Assert.Equal("inbox-planner", activity.WorkflowSource);

        if (outcome == "item")
        {
            Assert.Equal(1, await verify.ExecuteScalarAsync<int>(
                "SELECT count(*) FROM tracked_items WHERE trip_id = @TripId", new { TripId = tripId }));
            Assert.Equal(1, await verify.ExecuteScalarAsync<int>(
                "SELECT count(*) FROM trip_updates WHERE trip_id = @TripId AND operation = 'item.created'",
                new { TripId = tripId }));
            Assert.Equal(1, await verify.ExecuteScalarAsync<int>(
                "SELECT count(*) FROM parsed_item_drafts WHERE parsed_item_draft_id = @DraftId AND review_status = 'confirmed' AND tracked_item_id IS NOT NULL",
                new { DraftId = draftId }));
        }
        else
        {
            Assert.Equal(1, await verify.ExecuteScalarAsync<int>(
                "SELECT count(*) FROM trip_legs WHERE trip_id = @TripId", new { TripId = tripId }));
            Assert.Equal(1, await verify.ExecuteScalarAsync<int>(
                "SELECT count(*) FROM trip_updates WHERE trip_id = @TripId AND operation = 'leg.created'",
                new { TripId = tripId }));
            Assert.Equal(1, await verify.ExecuteScalarAsync<int>(
                "SELECT count(*) FROM parsed_item_drafts WHERE parsed_item_draft_id = @DraftId AND review_status = 'confirmed' AND created_trip_leg_id IS NOT NULL",
                new { DraftId = draftId }));
        }
    }

    [Fact]
    public async Task DiscardedDraftCannotBeConfirmedAndProducesNoActivity()
    {
        var userId = $"discard-draft-{Guid.NewGuid():N}";
        var tripId = Guid.NewGuid();
        var draftId = Guid.NewGuid();
        var inboxEmailId = Guid.NewGuid();
        var start = new DateTime(2026, 9, 12, 9, 0, 0);
        await using (var connection = await factory.OpenAsync())
        {
            await connection.ExecuteAsync(
                """
                INSERT INTO trips (trip_id, owner_user_id, name, start_date, end_date)
                VALUES (@TripId, @UserId, 'Discarded draft test', DATE '2026-09-10', DATE '2026-09-20');

                INSERT INTO inbox_emails
                    (inbox_email_id, user_id, sender, subject, body_text, received_at, dedupe_hash, parse_status)
                VALUES
                    (@EmailId, @UserId, 'sender@example.test', 'Booking', 'Parsed body', now(), @DedupeHash, 'parsed');

                INSERT INTO parsed_item_drafts
                    (parsed_item_draft_id, inbox_email_id, user_id, trip_id, item_type, title,
                     start_local, start_timezone_id, end_local, end_timezone_id, confidence,
                     proposed_outcome, origin, destination, transportation_mode, travel_cost, leg_kind)
                VALUES
                    (@DraftId, @EmailId, @UserId, @TripId, 'activity', 'Discarded proposal',
                     @StartLocal, 'UTC', @EndLocal, 'UTC', 0.95,
                     'item', 'AAA', 'BBB', 'flight', 250, 'travel')
                """,
                new
                {
                    TripId = tripId,
                    UserId = userId,
                    EmailId = inboxEmailId,
                    DedupeHash = Guid.NewGuid().ToString(),
                    DraftId = draftId,
                    StartLocal = start,
                    EndLocal = start.AddHours(2)
                });
        }

        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.TestUserHeader, userId);
        client.DefaultRequestHeaders.Add(TestAuthHandler.TestNameHeader, "Inbox Actor");
        client.DefaultRequestHeaders.Add(TestAuthHandler.TestEmailHeader, $"{userId}@example.test");
        client.DefaultRequestHeaders.Add(TestAuthHandler.TestScopeHeader, "access_as_user");

        Assert.Equal(HttpStatusCode.NoContent,
            (await client.PostAsync($"/api/email-ingestion/drafts/{draftId}/discard", content: null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await client.PostAsync($"/api/email-ingestion/drafts/{draftId}/confirm", content: null)).StatusCode);

        await using var verify = await factory.OpenAsync();
        Assert.Equal(0, await verify.ExecuteScalarAsync<int>(
            "SELECT count(*) FROM trip_updates WHERE trip_id = @TripId", new { TripId = tripId }));
        Assert.Equal(0, await verify.ExecuteScalarAsync<int>(
            "SELECT count(*) FROM tracked_items WHERE trip_id = @TripId", new { TripId = tripId }));
    }

    private sealed record ActivityRow(long Count, string ActorUserId, string ActorDisplayName, string WorkflowSource);
}
