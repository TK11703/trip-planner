using System.Net;
using System.Net.Http.Json;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using TripPlanner.Contracts.Errors;
using TripPlanner.Contracts.TripUpdates;
using TripPlanner.Web.Components.Trips;
using TripPlanner.Web.Features.TripUpdates;

namespace TripPlanner.Web.Tests.TripUpdates;

public sealed class TripNoteComposerTests
{
    [Fact]
    public async Task Client_SendsNoteRequestAndReadsCreatedEntry()
    {
        var tripId = Guid.NewGuid();
        var requestId = Guid.NewGuid();
        HttpRequestMessage? captured = null;
        var entry = Entry(tripId, requestId);
        using var http = CreateClient((request, _) =>
        {
            captured = request;
            return Task.FromResult(JsonResponse(HttpStatusCode.Created, entry));
        });
        var client = new TripUpdatesApiClient(http);

        var result = await client.CreateNoteAsync(tripId, new CreateTripNoteRequest(requestId, "My note"));

        Assert.Equal($"/api/trips/{tripId}/updates/notes", captured!.RequestUri!.AbsolutePath);
        Assert.Equal(HttpMethod.Post, captured.Method);
        var body = await captured.Content!.ReadFromJsonAsync<CreateTripNoteRequest>();
        Assert.Equal(requestId, body!.ClientRequestId);
        Assert.Equal("My note", body.Message);
        Assert.Equal(entry, result);
    }

    [Fact]
    public async Task Client_EncodesCursorAndPageSize()
    {
        var tripId = Guid.NewGuid();
        HttpRequestMessage? captured = null;
        using var http = CreateClient((request, _) =>
        {
            captured = request;
            return Task.FromResult(JsonResponse(HttpStatusCode.OK, new TripUpdatePageResponse(Array.Empty<TripUpdateResponse>())));
        });
        var client = new TripUpdatesApiClient(http);

        var result = await client.GetPageAsync(tripId, 12, "a cursor/+");

        Assert.Empty(result.Items);
        Assert.Equal($"/api/trips/{tripId}/updates", captured!.RequestUri!.AbsolutePath);
        Assert.Contains("pageSize=12", captured.RequestUri.Query, StringComparison.Ordinal);
        Assert.Contains("before=a%20cursor%2F%2B", captured.RequestUri.Query, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Client_MapsConflictToSafeExplicitFailure()
    {
        using var http = CreateClient((_, _) => Task.FromResult(JsonResponse(
            HttpStatusCode.Conflict,
            ApiError.ValidationFailed("This request id is already used for different text."))));
        var client = new TripUpdatesApiClient(http);

        var failure = await Assert.ThrowsAsync<TripUpdatesApiException>(() =>
            client.CreateNoteAsync(Guid.NewGuid(), new CreateTripNoteRequest(Guid.NewGuid(), "Retry")));

        Assert.Equal(HttpStatusCode.Conflict, failure.StatusCode);
        Assert.Contains("request id", failure.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Client_DoesNotTurnMalformedSuccessfulBodyIntoEmptyFeed()
    {
        using var http = CreateClient((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("null", System.Text.Encoding.UTF8, "application/json")
        }));
        var client = new TripUpdatesApiClient(http);

        var failure = await Assert.ThrowsAsync<TripUpdatesApiException>(() => client.GetPageAsync(Guid.NewGuid()));
        Assert.Contains("invalid response", failure.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Composer_RejectsBlankInputWithoutCallingApi()
    {
        using var context = new BunitContext();
        var api = new RecordingClient();
        context.Services.AddSingleton<ITripUpdatesApiClient>(api);
        var cut = context.Render<TripNoteComposer>(parameters => parameters
            .Add(component => component.TripId, Guid.NewGuid()));

        cut.Find("form").Submit();

        Assert.Contains("Enter a note", cut.Markup, StringComparison.Ordinal);
        Assert.Empty(api.NoteRequests);
    }

    [Fact]
    public void Composer_EnforcesTheFiveHundredCharacterBoundary()
    {
        using var context = new BunitContext();
        var api = new RecordingClient();
        context.Services.AddSingleton<ITripUpdatesApiClient>(api);
        var cut = context.Render<TripNoteComposer>(parameters => parameters
            .Add(component => component.TripId, Guid.NewGuid()));
        var text = new string('n', TripUpdateLimits.MaximumMessageLength);

        cut.Find("textarea").Input(text);
        cut.Find("form").Submit();
        cut.WaitForAssertion(() => Assert.Single(api.NoteRequests));
        Assert.Equal(TripUpdateLimits.MaximumMessageLength, api.NoteRequests[0].Message!.Length);

        cut.Find("textarea").Input(new string('x', TripUpdateLimits.MaximumMessageLength + 1));
        cut.Find("form").Submit();
        cut.WaitForAssertion(() => Assert.Contains($"must be {TripUpdateLimits.MaximumMessageLength} characters or fewer", cut.Markup));
        Assert.Single(api.NoteRequests);
    }

    [Fact]
    public void Composer_SanitizesControlCharactersAndKeepsSubmittedContentPlainText()
    {
        using var context = new BunitContext();
        var api = new RecordingClient();
        context.Services.AddSingleton<ITripUpdatesApiClient>(api);
        var cut = context.Render<TripNoteComposer>(parameters => parameters
            .Add(component => component.TripId, Guid.NewGuid()));

        cut.Find("textarea").Input("<script>alert(1)</script>\u0001\r\nKeep this text.");
        cut.Find("form").Submit();

        cut.WaitForAssertion(() => Assert.Single(api.NoteRequests));
        Assert.Equal("<script>alert(1)</script>\nKeep this text.", api.NoteRequests[0].Message);
    }

    [Fact]
    public void Composer_RetainsDraftAndRequestIdAfterFailureAndRetry()
    {
        using var context = new BunitContext();
        var tripId = Guid.NewGuid();
        var api = new RecordingClient
        {
            NoteHandler = (_, attempt, _) => attempt == 1
                ? Task.FromException<TripUpdateResponse>(new TripUpdatesApiException(HttpStatusCode.ServiceUnavailable, "Try again."))
                : Task.FromResult(Entry(tripId, Guid.NewGuid()))
        };
        context.Services.AddSingleton<ITripUpdatesApiClient>(api);
        var cut = context.Render<TripNoteComposer>(parameters => parameters
            .Add(component => component.TripId, tripId));
        cut.Find("textarea").Input("Keep this note");

        cut.Find("form").Submit();
        cut.WaitForAssertion(() => Assert.Contains("Keep this note", cut.Find("textarea").GetAttribute("value")));
        var firstRequestId = Assert.Single(api.NoteRequests).ClientRequestId;

        cut.Find("form").Submit();
        cut.WaitForAssertion(() => Assert.Contains("Note added.", cut.Markup));

        Assert.Equal(2, api.NoteRequests.Count);
        Assert.All(api.NoteRequests, request => Assert.Equal(firstRequestId, request.ClientRequestId));
        Assert.Equal("Keep this note", api.NoteRequests[0].Message);
        Assert.Empty(cut.Find("textarea").GetAttribute("value") ?? string.Empty);
    }

    private static HttpClient CreateClient(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send)
        => new(new Handler(send)) { BaseAddress = new Uri("https://trip-planner.test") };

    private static HttpResponseMessage JsonResponse<T>(HttpStatusCode statusCode, T value)
        => new(statusCode) { Content = JsonContent.Create(value) };

    private static TripUpdateResponse Entry(Guid tripId, Guid id)
        => new(id, tripId, "note", "note.added", "trip", tripId, "Test trip", true,
            "My note", "Traveler", "application", DateTimeOffset.UtcNow);

    private sealed class RecordingClient : ITripUpdatesApiClient
    {
        public List<CreateTripNoteRequest> NoteRequests { get; } = [];
        public Func<Guid, int, CancellationToken, Task<TripUpdateResponse>>? NoteHandler { get; init; }

        public Task<TripUpdatePageResponse> GetPageAsync(Guid tripId, int pageSize = TripUpdateLimits.DefaultPageSize,
            string? before = null, CancellationToken cancellationToken = default)
            => Task.FromResult(new TripUpdatePageResponse(Array.Empty<TripUpdateResponse>()));

        public Task<TripUpdateResponse> CreateNoteAsync(Guid tripId, CreateTripNoteRequest request,
            CancellationToken cancellationToken = default)
        {
            NoteRequests.Add(request);
            return NoteHandler?.Invoke(tripId, NoteRequests.Count, cancellationToken)
                ?? Task.FromResult(Entry(tripId, request.ClientRequestId));
        }
    }

    private sealed class Handler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => send(request, cancellationToken);
    }
}
