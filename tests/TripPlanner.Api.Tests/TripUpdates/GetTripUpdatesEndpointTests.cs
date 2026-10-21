using System.Net;
using System.Net.Http.Json;
using Dapper;
using TripPlanner.Api.Tests.Infrastructure;
using TripPlanner.Contracts.TripUpdates;

namespace TripPlanner.Api.Tests.TripUpdates;

[Collection(PostgresApiFactory.ApiPostgresCollectionName)]
public sealed class GetTripUpdatesEndpointTests(PostgresApiFactory factory)
{
    [Fact]
    public async Task FeedPaginatesNewestFirstAndViewerCanRead()
    {
        var owner = NewUser("owner");
        var viewer = NewUser("viewer");
        var tripId = await SeedTripAsync(owner, viewer);
        using var ownerClient = ClientFor(owner);
        for (var i = 0; i < 3; i++)
        {
            var note = new CreateTripNoteRequest(Guid.NewGuid(), $"Note {i}");
            var created = await ownerClient.PostAsJsonAsync($"/api/trips/{tripId}/updates/notes", note);
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        }

        using var viewerClient = ClientFor(viewer);
        var first = await viewerClient.GetFromJsonAsync<TripUpdatePageResponse>(
            $"/api/trips/{tripId}/updates?pageSize=1");
        Assert.NotNull(first);
        Assert.Single(first.Items);
        Assert.NotNull(first.NextCursor);

        var second = await viewerClient.GetFromJsonAsync<TripUpdatePageResponse>(
            $"/api/trips/{tripId}/updates?pageSize=1&before={Uri.EscapeDataString(first.NextCursor!)}");
        Assert.NotNull(second);
        Assert.Single(second.Items);
        Assert.NotEqual(first.Items[0].TripUpdateId, second.Items[0].TripUpdateId);
        Assert.True(first.Items[0].RecordedAtUtc >= second.Items[0].RecordedAtUtc);
    }

    [Fact]
    public async Task InvalidOrCrossTripCursorAndPageSizeAreRejected()
    {
        var owner = NewUser("owner");
        var firstTrip = await SeedTripAsync(owner);
        var secondTrip = await SeedTripAsync(owner);
        using var client = ClientFor(owner);
        var note = await client.PostAsJsonAsync(
            $"/api/trips/{firstTrip}/updates/notes",
            new CreateTripNoteRequest(Guid.NewGuid(), "Cursor source"));
        Assert.Equal(HttpStatusCode.Created, note.StatusCode);
        var secondNote = await client.PostAsJsonAsync(
            $"/api/trips/{firstTrip}/updates/notes",
            new CreateTripNoteRequest(Guid.NewGuid(), "Cursor second"));
        Assert.Equal(HttpStatusCode.Created, secondNote.StatusCode);
        var firstPage = await client.GetFromJsonAsync<TripUpdatePageResponse>(
            $"/api/trips/{firstTrip}/updates?pageSize=1");
        Assert.NotNull(firstPage);

        var invalidCursor = await client.GetAsync($"/api/trips/{firstTrip}/updates?before=not-a-cursor");
        var wrongTripCursor = await client.GetAsync(
            $"/api/trips/{secondTrip}/updates?before={Uri.EscapeDataString(firstPage.NextCursor!)}");
        var lowSize = await client.GetAsync($"/api/trips/{firstTrip}/updates?pageSize=0");
        var highSize = await client.GetAsync($"/api/trips/{firstTrip}/updates?pageSize=101");

        Assert.Equal(HttpStatusCode.BadRequest, invalidCursor.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, wrongTripCursor.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, lowSize.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, highSize.StatusCode);
    }

    [Fact]
    public async Task AuthorizedEmptyFeedIsDifferentFromDeniedTrip()
    {
        var owner = NewUser("owner");
        var viewer = NewUser("viewer");
        var stranger = NewUser("stranger");
        var tripId = await SeedTripAsync(owner, viewer);
        using var viewerClient = ClientFor(viewer);
        using var strangerClient = ClientFor(stranger);

        var empty = await viewerClient.GetFromJsonAsync<TripUpdatePageResponse>($"/api/trips/{tripId}/updates");
        var denied = await strangerClient.GetAsync($"/api/trips/{tripId}/updates");

        Assert.NotNull(empty);
        Assert.Empty(empty.Items);
        Assert.Equal(HttpStatusCode.NotFound, denied.StatusCode);
    }

    private HttpClient ClientFor(string userId)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.TestUserHeader, userId);
        client.DefaultRequestHeaders.Add(TestAuthHandler.TestNameHeader, "Feed Reader");
        client.DefaultRequestHeaders.Add(TestAuthHandler.TestEmailHeader, $"{userId}@example.test");
        return client;
    }

    private async Task<Guid> SeedTripAsync(string owner, string? viewer = null)
    {
        var tripId = Guid.NewGuid();
        await using var connection = await factory.OpenAsync();
        await connection.ExecuteAsync(
            """
            INSERT INTO trips (trip_id, owner_user_id, name, start_date, end_date)
            VALUES (@TripId, @Owner, 'Feed API test', DATE '2026-07-10', DATE '2026-07-20')
            """,
            new { TripId = tripId, Owner = owner });
        if (viewer is not null)
        {
            await connection.ExecuteAsync(
                """
                INSERT INTO trip_shares (trip_id, member_user_id, member_email, access_level, created_by_user_id)
                VALUES (@TripId, @Viewer, @Email, 'viewer', @Owner)
                """,
                new { TripId = tripId, Viewer = viewer, Email = $"{viewer}@example.test", Owner = owner });
        }
        return tripId;
    }

    private static string NewUser(string prefix) => $"{prefix}-{Guid.NewGuid():N}";
}
