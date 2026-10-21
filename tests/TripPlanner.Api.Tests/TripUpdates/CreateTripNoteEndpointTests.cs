using System.Net;
using System.Net.Http.Json;
using Dapper;
using TripPlanner.Api.Tests.Infrastructure;
using TripPlanner.Contracts.TripUpdates;
using Xunit;

namespace TripPlanner.Api.Tests.TripUpdates;

[Collection(PostgresApiFactory.ApiPostgresCollectionName)]
public sealed class CreateTripNoteEndpointTests(PostgresApiFactory factory)
{
    [Fact]
    public async Task Collaborator_CanCreateAndReadNote_UsingClaimAttribution()
    {
        var owner = NewUser("owner");
        var collaborator = NewUser("collaborator");
        var tripId = await SeedTripAsync(owner, collaborator, "collaborator");
        using var client = ClientFor(collaborator, "Casey Traveler");

        var response = await client.PostAsJsonAsync(
            $"/api/trips/{tripId}/updates/notes",
            new CreateTripNoteRequest(Guid.NewGuid(), "  Meet downstairs.  "));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<TripUpdateResponse>();
        Assert.NotNull(created);
        Assert.Equal("note", created.Category);
        Assert.Equal("note.added", created.Operation);
        Assert.Equal(tripId, created.TripId);
        Assert.Equal("Casey Traveler", created.ActorDisplayName);
        Assert.Equal("Meet downstairs.", created.Message);
        Assert.Equal("application", created.WorkflowSource);
        Assert.True(created.RecordedAtUtc.Offset == TimeSpan.Zero);

        var page = await client.GetFromJsonAsync<TripUpdatePageResponse>($"/api/trips/{tripId}/updates");
        Assert.NotNull(page);
        Assert.Equal(created.TripUpdateId, Assert.Single(page.Items).TripUpdateId);
    }

    [Fact]
    public async Task NoteRequest_CannotSpoofActorCategoryOrSubject()
    {
        var owner = NewUser("owner");
        var tripId = await SeedTripAsync(owner);
        using var client = ClientFor(owner, "Real Traveler");
        var requestId = Guid.NewGuid();
        var response = await client.PostAsJsonAsync(
            $"/api/trips/{tripId}/updates/notes",
            new
            {
                clientRequestId = requestId,
                message = "Literal note",
                actorUserId = "spoofed-id",
                actorDisplayName = "Spoofed Name",
                category = "share",
                subjectType = "item",
                subjectId = Guid.NewGuid(),
                recordedAtUtc = DateTimeOffset.UnixEpoch,
                workflowSource = "inbox-planner"
            });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var entry = await response.Content.ReadFromJsonAsync<TripUpdateResponse>();
        Assert.NotNull(entry);
        Assert.Equal("note", entry.Category);
        Assert.Equal("trip", entry.SubjectType);
        Assert.Equal(tripId, entry.SubjectId);
        Assert.Equal("Real Traveler", entry.ActorDisplayName);
        Assert.NotEqual(DateTimeOffset.UnixEpoch, entry.RecordedAtUtc);
    }

    [Fact]
    public async Task BlankAndOversizedMessages_AreRejectedWithoutPersistence()
    {
        var owner = NewUser("owner");
        var tripId = await SeedTripAsync(owner);
        using var client = ClientFor(owner, "Owner");

        var blank = await client.PostAsJsonAsync(
            $"/api/trips/{tripId}/updates/notes",
            new CreateTripNoteRequest(Guid.NewGuid(), " \t "));
        var tooLong = await client.PostAsJsonAsync(
            $"/api/trips/{tripId}/updates/notes",
            new CreateTripNoteRequest(Guid.NewGuid(), new string('x', TripUpdateLimits.MaximumMessageLength + 1)));
        var exactLength = await client.PostAsJsonAsync(
            $"/api/trips/{tripId}/updates/notes",
            new CreateTripNoteRequest(Guid.NewGuid(), new string('x', TripUpdateLimits.MaximumMessageLength)));
        var emptyRequestId = await client.PostAsJsonAsync(
            $"/api/trips/{tripId}/updates/notes",
            new CreateTripNoteRequest(Guid.Empty, "Valid"));

        Assert.Equal(HttpStatusCode.BadRequest, blank.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
        Assert.Equal(HttpStatusCode.Created, exactLength.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, emptyRequestId.StatusCode);
        var created = await exactLength.Content.ReadFromJsonAsync<TripUpdateResponse>();
        Assert.NotNull(created);
        Assert.Equal(TripUpdateLimits.MaximumMessageLength, created.Message.Length);
        Assert.Equal(1, await CountUpdatesAsync(tripId));
    }

    [Fact]
    public async Task NoteMessage_RemovesControlCharactersAndPreservesMarkupAsLiteralText()
    {
        var owner = NewUser("owner");
        var tripId = await SeedTripAsync(owner);
        using var client = ClientFor(owner, "Owner");

        var response = await client.PostAsJsonAsync(
            $"/api/trips/{tripId}/updates/notes",
            new CreateTripNoteRequest(Guid.NewGuid(), "<script>alert(1)</script>\u0001\r\nMeet here."));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<TripUpdateResponse>();
        Assert.NotNull(created);
        Assert.Equal("<script>alert(1)</script>\nMeet here.", created.Message);
    }

    [Fact]
    public async Task ViewerAndUnrelatedUser_CannotWrite_AndAnonymousCannotRead()
    {
        var owner = NewUser("owner");
        var viewer = NewUser("viewer");
        var stranger = NewUser("stranger");
        var tripId = await SeedTripAsync(owner, viewer, "viewer");

        using var viewerClient = ClientFor(viewer, "Read Only");
        using var strangerClient = ClientFor(stranger, "Stranger");
        var viewerPost = await viewerClient.PostAsJsonAsync(
            $"/api/trips/{tripId}/updates/notes",
            new CreateTripNoteRequest(Guid.NewGuid(), "Not allowed"));
        var strangerGet = await strangerClient.GetAsync($"/api/trips/{tripId}/updates");
        using var anonymousClient = factory.CreateClient();
        var anonymousGet = await anonymousClient.GetAsync($"/api/trips/{tripId}/updates");

        Assert.Equal(HttpStatusCode.NotFound, viewerPost.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, strangerGet.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousGet.StatusCode);
        Assert.Equal(0, await CountUpdatesAsync(tripId));
    }

    private HttpClient ClientFor(string userId, string displayName)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.TestUserHeader, userId);
        client.DefaultRequestHeaders.Add(TestAuthHandler.TestNameHeader, displayName);
        client.DefaultRequestHeaders.Add(TestAuthHandler.TestEmailHeader, $"{userId}@example.test");
        return client;
    }

    private async Task<Guid> SeedTripAsync(string owner, string? sharee = null, string? access = null)
    {
        var tripId = Guid.NewGuid();
        await using var connection = await factory.OpenAsync();
        await connection.ExecuteAsync(
            """
            INSERT INTO trips (trip_id, owner_user_id, name, start_date, end_date)
            VALUES (@TripId, @Owner, 'Trip updates API test', DATE '2026-07-10', DATE '2026-07-20')
            """,
            new { TripId = tripId, Owner = owner });
        if (sharee is not null)
        {
            await connection.ExecuteAsync(
                """
                INSERT INTO trip_shares (trip_id, member_user_id, member_email, access_level, created_by_user_id)
                VALUES (@TripId, @Sharee, @Email, @Access, @Owner)
                """,
                new { TripId = tripId, Sharee = sharee, Email = $"{sharee}@example.test", Access = access, Owner = owner });
        }
        return tripId;
    }

    private async Task<int> CountUpdatesAsync(Guid tripId)
    {
        await using var connection = await factory.OpenAsync();
        return await connection.ExecuteScalarAsync<int>(
            "SELECT count(*) FROM trip_updates WHERE trip_id = @TripId",
            new { TripId = tripId });
    }

    private static string NewUser(string prefix) => $"{prefix}-{Guid.NewGuid():N}";
}
