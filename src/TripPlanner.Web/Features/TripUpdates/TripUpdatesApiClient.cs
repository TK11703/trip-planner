using System.Net;
using System.Net.Http.Json;
using TripPlanner.Contracts.Errors;
using TripPlanner.Contracts.TripUpdates;

namespace TripPlanner.Web.Features.TripUpdates;

public sealed class TripUpdatesApiClient(HttpClient http) : ITripUpdatesApiClient
{
    public async Task<TripUpdatePageResponse> GetPageAsync(
        Guid tripId,
        int pageSize = TripUpdateLimits.DefaultPageSize,
        string? before = null,
        CancellationToken cancellationToken = default)
    {
        var path = $"/api/trips/{tripId}/updates?pageSize={pageSize}";
        if (before is not null) path += $"&before={Uri.EscapeDataString(before)}";
        using var response = await http.GetAsync(path, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        var page = await response.Content.ReadFromJsonAsync<TripUpdatePageResponse>(cancellationToken: cancellationToken);
        return page ?? throw ProtocolFailure(response.StatusCode);
    }

    public async Task<TripUpdateResponse> CreateNoteAsync(
        Guid tripId,
        CreateTripNoteRequest request,
        CancellationToken cancellationToken = default)
    {
        using var response = await http.PostAsJsonAsync(
            $"/api/trips/{tripId}/updates/notes",
            request,
            cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        var entry = await response.Content.ReadFromJsonAsync<TripUpdateResponse>(cancellationToken: cancellationToken);
        return entry ?? throw ProtocolFailure(response.StatusCode);
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode) return;

        ApiError? error = null;
        try
        {
            error = await response.Content.ReadFromJsonAsync<ApiError>(cancellationToken: cancellationToken);
        }
        catch (System.Text.Json.JsonException)
        {
            // Non-ApiError responses are reduced to a stable, user-safe message below.
        }

        var message = response.StatusCode switch
        {
            HttpStatusCode.BadRequest => error?.Message ?? "Check the note and try again.",
            HttpStatusCode.Conflict => error?.Message ?? "This note could not be retried because its request id conflicts.",
            HttpStatusCode.NotFound or HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden
                => "You no longer have access to this trip.",
            _ => "Trip updates could not be saved or loaded. Please try again."
        };
        throw new TripUpdatesApiException(response.StatusCode, message);
    }

    private static TripUpdatesApiException ProtocolFailure(HttpStatusCode statusCode)
        => new(statusCode, "The trip updates service returned an invalid response.");
}
