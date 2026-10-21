using System.Net;
using System.Net.Http.Json;
using Dapper;
using TripPlanner.Api.Tests.Infrastructure;
using TripPlanner.Contracts.Trips;
using TripPlanner.Contracts.TripItems;
using TripPlanner.Contracts.TripUpdates;

namespace TripPlanner.Api.Tests.TripUpdates;

[Collection(PostgresApiFactory.ApiPostgresCollectionName)]
public sealed class TripMutationActivityEndpointTests(PostgresApiFactory factory)
{
    [Fact]
    public async Task SuccessfulMutationsRecordActualAttributedActivityAndNoOpsDoNot()
    {
        var owner = $"mutation-activity-{Guid.NewGuid():N}";
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.TestUserHeader, owner);
        client.DefaultRequestHeaders.Add(TestAuthHandler.TestNameHeader, "Authenticated Owner");
        client.DefaultRequestHeaders.Add(TestAuthHandler.TestEmailHeader, $"{owner}@example.test");
        client.DefaultRequestHeaders.Add(TestAuthHandler.TestScopeHeader, "access_as_user");
        var startDate = new DateOnly(2027, 1, 10);
        var endDate = new DateOnly(2027, 1, 20);

        var tripResponse = await client.PostAsJsonAsync("/api/trips",
            new CreateTripRequest("Activity journey", null, startDate, endDate));
        Assert.Equal(HttpStatusCode.Created, tripResponse.StatusCode);
        var createdTrip = (await tripResponse.Content.ReadFromJsonAsync<CreateTripResponse>())!;
        var tripId = createdTrip.TripId;

        var changedTrip = new UpdateTripRequest("Updated journey", "New description", startDate, endDate);
        Assert.Equal(HttpStatusCode.OK,
            (await client.PutAsJsonAsync($"/api/trips/{tripId}", changedTrip)).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await client.PutAsJsonAsync($"/api/trips/{tripId}", changedTrip)).StatusCode);

        var legStart = new DateTime(2027, 1, 12, 9, 0, 0);
        var legEnd = legStart.AddHours(2);
        var legRequest = new CreateTripLegRequest("Downtown stay", null, null, legStart, "UTC", legEnd, "UTC", null, "stay");
        var createLeg = await client.PostAsJsonAsync($"/api/trips/{tripId}/legs", legRequest);
        Assert.Equal(HttpStatusCode.Created, createLeg.StatusCode);
        var legId = Guid.Parse(createLeg.Headers.Location!.ToString().TrimEnd('/').Split('/')[^1]);
        var unchangedLeg = new UpdateTripLegRequest("Downtown stay", null, null, legStart, "UTC", legEnd, "UTC", null, "stay");
        Assert.Equal(HttpStatusCode.NoContent,
            (await client.PutAsJsonAsync($"/api/trips/{tripId}/legs/{legId}", unchangedLeg)).StatusCode);
        var updatedLeg = unchangedLeg with { Title = "Old Town stay" };
        Assert.Equal(HttpStatusCode.NoContent,
            (await client.PutAsJsonAsync($"/api/trips/{tripId}/legs/{legId}", updatedLeg)).StatusCode);

        var itemStart = legStart.AddMinutes(30);
        var itemRequest = new CreateTrackedItemRequest(
            legId, "activity", "Museum", "Old Town", itemStart, "UTC", null, null, "blue", null, "private note");
        var createItem = await client.PostAsJsonAsync($"/api/trips/{tripId}/items", itemRequest);
        Assert.Equal(HttpStatusCode.Created, createItem.StatusCode);
        var itemId = Guid.Parse(createItem.Headers.Location!.ToString().TrimEnd('/').Split('/')[^1]);
        var unchangedItem = new UpdateTrackedItemRequest(
            legId, "activity", "Museum", "Old Town", itemStart, "UTC", null, null, "blue", null, "private note");
        Assert.Equal(HttpStatusCode.NoContent,
            (await client.PutAsJsonAsync($"/api/trips/{tripId}/items/{itemId}", unchangedItem)).StatusCode);
        var updatedItem = unchangedItem with { Title = "Art museum" };
        Assert.Equal(HttpStatusCode.NoContent,
            (await client.PutAsJsonAsync($"/api/trips/{tripId}/items/{itemId}", updatedItem)).StatusCode);

        var memberId = $"shared-{Guid.NewGuid():N}";
        var share = new UpsertTripShareRequest(memberId, "Guest", $"{memberId}@example.test", TripAccessLevel.Viewer);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync($"/api/trips/{tripId}/shares", share)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync($"/api/trips/{tripId}/shares", share)).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await client.PutAsJsonAsync($"/api/trips/{tripId}/shares/{memberId}",
                new UpdateTripShareAccessRequest(TripAccessLevel.Collaborator))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent,
            (await client.DeleteAsync($"/api/trips/{tripId}/shares/{memberId}")).StatusCode);

        var note = await client.PostAsJsonAsync(
            $"/api/trips/{tripId}/updates/notes",
            new CreateTripNoteRequest(Guid.NewGuid(), "We are meeting by the fountain."));
        Assert.Equal(HttpStatusCode.Created, note.StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await client.GetAsync($"/api/trips/{tripId}/updates")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent,
            (await client.DeleteAsync($"/api/trips/{tripId}/items/{itemId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent,
            (await client.DeleteAsync($"/api/trips/{tripId}/legs/{legId}")).StatusCode);

        await using var connection = await factory.OpenAsync();
        var entries = (await connection.QueryAsync<ActivitySummary>(
            """
            SELECT operation AS "Operation", category AS "Category", actor_user_id AS "ActorUserId",
                   actor_display_name AS "ActorDisplayName", workflow_source AS "WorkflowSource",
                   subject_title AS "SubjectTitle", message AS "Message"
            FROM trip_updates
            WHERE trip_id = @TripId
            """,
            new { TripId = tripId })).ToArray();
        Assert.Equal(12, entries.Length);
        Assert.Equal(
            new[] { "trip.created", "trip.updated", "leg.created", "leg.updated", "item.created", "item.updated",
                "share.added", "share.updated", "share.removed", "note.added", "item.deleted", "leg.deleted" }
                .OrderBy(operation => operation, StringComparer.Ordinal),
            entries.Select(entry => entry.Operation).OrderBy(operation => operation, StringComparer.Ordinal));
        Assert.All(entries, entry =>
        {
            Assert.Equal(owner, entry.ActorUserId);
            Assert.Equal("Authenticated Owner", entry.ActorDisplayName);
            Assert.Equal("application", entry.WorkflowSource);
            Assert.DoesNotContain($"{memberId}@example.test", entry.SubjectTitle, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(memberId, entry.Message, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("private note", entry.Message, StringComparison.OrdinalIgnoreCase);
        });
    }

    private sealed record ActivitySummary(
        string Operation,
        string Category,
        string ActorUserId,
        string ActorDisplayName,
        string WorkflowSource,
        string SubjectTitle,
        string Message);
}
