using System.Net;
using TripPlanner.Contracts.TripUpdates;

namespace TripPlanner.Web.Features.TripUpdates;

public interface ITripUpdatesApiClient
{
    Task<TripUpdatePageResponse> GetPageAsync(
        Guid tripId,
        int pageSize = TripUpdateLimits.DefaultPageSize,
        string? before = null,
        CancellationToken cancellationToken = default);

    Task<TripUpdateResponse> CreateNoteAsync(
        Guid tripId,
        CreateTripNoteRequest request,
        CancellationToken cancellationToken = default);
}

public sealed class TripUpdatesApiException(HttpStatusCode statusCode, string message)
    : Exception(message)
{
    public HttpStatusCode StatusCode { get; } = statusCode;
}
