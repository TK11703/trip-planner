using TripPlanner.Contracts.TripUpdates;
using TripPlanner.Web.Features.TripUpdates;

namespace TripPlanner.Web.Tests.Infrastructure;

public sealed class StubTripUpdatesApiClient : ITripUpdatesApiClient
{
    public Func<Guid, int, string?, CancellationToken, Task<TripUpdatePageResponse>>? PageHandler { get; set; }
    public Func<Guid, CreateTripNoteRequest, CancellationToken, Task<TripUpdateResponse>>? NoteHandler { get; set; }
    public List<(Guid TripId, int PageSize, string? Cursor)> PageRequests { get; } = [];
    public List<(Guid TripId, CreateTripNoteRequest Request)> NoteRequests { get; } = [];

    public Task<TripUpdatePageResponse> GetPageAsync(
        Guid tripId,
        int pageSize = TripUpdateLimits.DefaultPageSize,
        string? before = null,
        CancellationToken cancellationToken = default)
    {
        PageRequests.Add((tripId, pageSize, before));
        return PageHandler?.Invoke(tripId, pageSize, before, cancellationToken)
            ?? Task.FromResult(new TripUpdatePageResponse(Array.Empty<TripUpdateResponse>()));
    }

    public Task<TripUpdateResponse> CreateNoteAsync(
        Guid tripId,
        CreateTripNoteRequest request,
        CancellationToken cancellationToken = default)
    {
        NoteRequests.Add((tripId, request));
        return NoteHandler?.Invoke(tripId, request, cancellationToken)
            ?? Task.FromResult(new TripUpdateResponse(
                Guid.NewGuid(), tripId, "note", "note.added", "trip", tripId, "Trip", true,
                request.Message?.Trim() ?? string.Empty, "Traveler", "application", DateTimeOffset.UtcNow));
    }
}
