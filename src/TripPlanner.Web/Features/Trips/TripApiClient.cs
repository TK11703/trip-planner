using System.Net.Http.Json;
using TripPlanner.Contracts.Errors;
using TripPlanner.Contracts.Places;
using TripPlanner.Contracts.Timeline;
using TripPlanner.Contracts.TripItems;
using TripPlanner.Contracts.Trips;

namespace TripPlanner.Web.Features.Trips;

public interface ITripApiClient
{
    Task<TripListResponse> GetTripsAsync(int page = 1, int pageSize = 12, CancellationToken ct = default);
    Task<TripListResponse> GetOwnedTripsAsync(int page = 1, int pageSize = 12, CancellationToken ct = default)
        => GetTripsAsync(page, pageSize, ct);
    Task<TripListResponse> GetSharedTripsAsync(int page = 1, int pageSize = 12, CancellationToken ct = default)
        => GetTripsAsync(page, pageSize, ct);
    Task<TripListResponse> GetFilteredTripsAsync(TripListScope scope, int page, int pageSize, string? search, DateOnly? dateFrom, DateOnly? dateTo, CancellationToken ct = default)
        => scope == TripListScope.Shared ? GetSharedTripsAsync(page, pageSize, ct) : GetOwnedTripsAsync(page, pageSize, ct);
    Task<IReadOnlyList<TripSummary>> GetRecentAsync(int? limit = null, CancellationToken ct = default);
    Task<TripDetail?> GetDetailAsync(Guid tripId, CancellationToken ct = default);
    Task<CreateTripResponse> CreateAsync(CreateTripRequest request, CancellationToken ct = default);
    Task<CreateTripResponse> UpdateAsync(Guid tripId, UpdateTripRequest request, CancellationToken ct = default);
    Task DeleteTripAsync(Guid tripId, CancellationToken ct = default);

    Task CreateLegAsync(Guid tripId, CreateTripLegRequest request, CancellationToken ct = default);
    Task UpdateLegAsync(Guid tripId, Guid tripLegId, UpdateTripLegRequest request, CancellationToken ct = default);
    Task DeleteLegAsync(Guid tripId, Guid tripLegId, CancellationToken ct = default);
    Task<TripLegDefaultsResponse?> GetLegDefaultsAsync(Guid tripId, CancellationToken ct = default);

    Task CreateItemAsync(Guid tripId, CreateTrackedItemRequest request, CancellationToken ct = default);
    Task UpdateItemAsync(Guid tripId, Guid trackedItemId, UpdateTrackedItemRequest request, CancellationToken ct = default);
    Task DeleteItemAsync(Guid tripId, Guid trackedItemId, CancellationToken ct = default);

    Task<TripTimelineResponse?> GetTimelineAsync(Guid tripId, CancellationToken ct = default);

    Task<TripMapResponse> GetTripMapAsync(Guid tripId, CancellationToken ct = default);

    Task<IReadOnlyList<TripShareMember>> GetSharesAsync(Guid tripId, CancellationToken ct = default);
    Task<IReadOnlyList<DirectoryUserResult>> SearchDirectoryUsersAsync(Guid tripId, string query, CancellationToken ct = default);
    Task<TripShareMember> UpsertShareAsync(Guid tripId, UpsertTripShareRequest request, CancellationToken ct = default);
    Task<TripShareMember> UpdateShareAccessAsync(Guid tripId, string userId, UpdateTripShareAccessRequest request, CancellationToken ct = default);
    Task RemoveShareAsync(Guid tripId, string userId, CancellationToken ct = default);

    Task<IReadOnlyList<PlaceSuggestion>> SuggestPlacesAsync(string query, CancellationToken ct = default);
}

public sealed class TripApiClient : ITripApiClient
{
    private readonly HttpClient _http;
    public TripApiClient(HttpClient http) => _http = http;

    public async Task<TripListResponse> GetTripsAsync(int page = 1, int pageSize = 12, CancellationToken ct = default)
    {
        var result = await _http.GetFromJsonAsync<TripListResponse>($"/api/trips?page={page}&pageSize={pageSize}", ct);
        return result ?? new TripListResponse(Array.Empty<TripSummary>(), page, pageSize, 0);
    }

    public Task<TripListResponse> GetOwnedTripsAsync(int page = 1, int pageSize = 12, CancellationToken ct = default)
        => GetScopedTripsAsync("owned", page, pageSize, ct);

    public Task<TripListResponse> GetSharedTripsAsync(int page = 1, int pageSize = 12, CancellationToken ct = default)
        => GetScopedTripsAsync("shared", page, pageSize, ct);

    public async Task<TripListResponse> GetFilteredTripsAsync(
        TripListScope scope,
        int page,
        int pageSize,
        string? search,
        DateOnly? dateFrom,
        DateOnly? dateTo,
        CancellationToken ct = default)
    {
        var scopeToken = scope switch
        {
            TripListScope.Shared => "shared",
            TripListScope.Accessible => "accessible",
            _ => "owned"
        };
        var query = new List<string>
        {
            $"scope={scopeToken}",
            $"page={page}",
            $"pageSize={pageSize}"
        };
        if (!string.IsNullOrWhiteSpace(search)) query.Add($"q={Uri.EscapeDataString(search.Trim())}");
        if (dateFrom is { } from) query.Add($"from={from:yyyy-MM-dd}");
        if (dateTo is { } to) query.Add($"to={to:yyyy-MM-dd}");
        var path = $"/api/trips?{string.Join('&', query)}";
        var result = await _http.GetFromJsonAsync<TripListResponse>(path, ct);
        return result ?? new TripListResponse(Array.Empty<TripSummary>(), page, pageSize, 0);
    }

    private async Task<TripListResponse> GetScopedTripsAsync(string scope, int page, int pageSize, CancellationToken ct)
    {
        var result = await _http.GetFromJsonAsync<TripListResponse>(
            $"/api/trips?scope={scope}&page={page}&pageSize={pageSize}", ct);
        return result ?? new TripListResponse(Array.Empty<TripSummary>(), page, pageSize, 0);
    }

    public async Task<IReadOnlyList<TripSummary>> GetRecentAsync(int? limit = null, CancellationToken ct = default)
    {
        var path = limit is null ? "/api/trips/recent" : $"/api/trips/recent?limit={limit}";
        var result = await _http.GetFromJsonAsync<TripSummary[]>(path, ct);
        return result ?? Array.Empty<TripSummary>();
    }

    public async Task<TripDetail?> GetDetailAsync(Guid tripId, CancellationToken ct = default)
    {
        var resp = await _http.GetAsync($"/api/trips/{tripId}", ct);
        if (!resp.IsSuccessStatusCode) return null;
        return await resp.Content.ReadFromJsonAsync<TripDetail>(cancellationToken: ct);
    }

    public async Task<CreateTripResponse> CreateAsync(CreateTripRequest request, CancellationToken ct = default)
    {
        var resp = await _http.PostAsJsonAsync("/api/trips", request, ct);
        resp.EnsureSuccessStatusCode();
        return (await resp.Content.ReadFromJsonAsync<CreateTripResponse>(cancellationToken: ct))!;
    }

    public async Task<CreateTripResponse> UpdateAsync(Guid tripId, UpdateTripRequest request, CancellationToken ct = default)
    {
        var resp = await _http.PutAsJsonAsync($"/api/trips/{tripId}", request, ct);
        resp.EnsureSuccessStatusCode();
        return (await resp.Content.ReadFromJsonAsync<CreateTripResponse>(cancellationToken: ct))!;
    }

    public async Task DeleteTripAsync(Guid tripId, CancellationToken ct = default)
        => await EnsureSuccessAsync(await _http.DeleteAsync($"/api/trips/{tripId}", ct), ct);

    public async Task CreateLegAsync(Guid tripId, CreateTripLegRequest request, CancellationToken ct = default)
        => await EnsureSuccessAsync(await _http.PostAsJsonAsync($"/api/trips/{tripId}/legs", request, ct), ct);

    public async Task UpdateLegAsync(Guid tripId, Guid tripLegId, UpdateTripLegRequest request, CancellationToken ct = default)
        => await EnsureSuccessAsync(await _http.PutAsJsonAsync($"/api/trips/{tripId}/legs/{tripLegId}", request, ct), ct);

    public async Task DeleteLegAsync(Guid tripId, Guid tripLegId, CancellationToken ct = default)
        => await EnsureSuccessAsync(await _http.DeleteAsync($"/api/trips/{tripId}/legs/{tripLegId}", ct), ct);

    public async Task<TripLegDefaultsResponse?> GetLegDefaultsAsync(Guid tripId, CancellationToken ct = default)
    {
        var resp = await _http.GetAsync($"/api/trips/{tripId}/legs/defaults", ct);
        if (!resp.IsSuccessStatusCode) return null;
        return await resp.Content.ReadFromJsonAsync<TripLegDefaultsResponse>(cancellationToken: ct);
    }

    public async Task CreateItemAsync(Guid tripId, CreateTrackedItemRequest request, CancellationToken ct = default)
        => await EnsureSuccessAsync(await _http.PostAsJsonAsync($"/api/trips/{tripId}/items", request, ct), ct);

    public async Task UpdateItemAsync(Guid tripId, Guid trackedItemId, UpdateTrackedItemRequest request, CancellationToken ct = default)
        => await EnsureSuccessAsync(await _http.PutAsJsonAsync($"/api/trips/{tripId}/items/{trackedItemId}", request, ct), ct);

    public async Task DeleteItemAsync(Guid tripId, Guid trackedItemId, CancellationToken ct = default)
        => await EnsureSuccessAsync(await _http.DeleteAsync($"/api/trips/{tripId}/items/{trackedItemId}", ct), ct);

    public async Task<TripTimelineResponse?> GetTimelineAsync(Guid tripId, CancellationToken ct = default)
    {
        var resp = await _http.GetAsync($"/api/trips/{tripId}/timeline", ct);
        if (!resp.IsSuccessStatusCode) return null;
        return await resp.Content.ReadFromJsonAsync<TripTimelineResponse>(cancellationToken: ct);
    }

    public async Task<TripMapResponse> GetTripMapAsync(Guid tripId, CancellationToken ct = default)
    {
        using var resp = await _http.GetAsync($"/api/trips/{tripId}/map", ct);
        await EnsureSuccessAsync(resp, ct);
        var result = await resp.Content.ReadFromJsonAsync<TripMapResponse>(cancellationToken: ct);
        return result ?? throw new InvalidOperationException("The map response was empty.");
    }

    public async Task<IReadOnlyList<TripShareMember>> GetSharesAsync(Guid tripId, CancellationToken ct = default)
    {
        var result = await _http.GetFromJsonAsync<TripShareMember[]>($"/api/trips/{tripId}/shares", ct);
        return result ?? Array.Empty<TripShareMember>();
    }

    public async Task<IReadOnlyList<DirectoryUserResult>> SearchDirectoryUsersAsync(Guid tripId, string query, CancellationToken ct = default)
    {
        var resp = await _http.GetAsync($"/api/trips/{tripId}/shares/directory-users?query={Uri.EscapeDataString(query)}", ct);
        // Surface failures instead of returning empty, which the modal cannot tell apart from "no matches".
        await EnsureSuccessAsync(resp, ct);
        var result = await resp.Content.ReadFromJsonAsync<DirectoryUserResult[]>(cancellationToken: ct);
        return result ?? Array.Empty<DirectoryUserResult>();
    }

    public async Task<TripShareMember> UpsertShareAsync(Guid tripId, UpsertTripShareRequest request, CancellationToken ct = default)
    {
        var resp = await _http.PostAsJsonAsync($"/api/trips/{tripId}/shares", request, ct);
        await EnsureSuccessAsync(resp, ct);
        return (await resp.Content.ReadFromJsonAsync<TripShareMember>(cancellationToken: ct))!;
    }

    public async Task<TripShareMember> UpdateShareAccessAsync(Guid tripId, string userId, UpdateTripShareAccessRequest request, CancellationToken ct = default)
    {
        var resp = await _http.PutAsJsonAsync($"/api/trips/{tripId}/shares/{Uri.EscapeDataString(userId)}", request, ct);
        await EnsureSuccessAsync(resp, ct);
        return (await resp.Content.ReadFromJsonAsync<TripShareMember>(cancellationToken: ct))!;
    }

    public async Task RemoveShareAsync(Guid tripId, string userId, CancellationToken ct = default)
        => await EnsureSuccessAsync(await _http.DeleteAsync($"/api/trips/{tripId}/shares/{Uri.EscapeDataString(userId)}", ct), ct);

    public async Task<IReadOnlyList<PlaceSuggestion>> SuggestPlacesAsync(string query, CancellationToken ct = default)
    {
        var resp = await _http.GetAsync($"/api/places/suggest?q={Uri.EscapeDataString(query)}", ct);
        if (!resp.IsSuccessStatusCode) return Array.Empty<PlaceSuggestion>();
        var result = await resp.Content.ReadFromJsonAsync<PlaceSuggestion[]>(cancellationToken: ct);
        return result ?? Array.Empty<PlaceSuggestion>();
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        ApiError? error = null;
        try
        {
            error = await response.Content.ReadFromJsonAsync<ApiError>(cancellationToken: ct);
        }
        catch
        {
            // Response body was not a structured ApiError; fall back to a generic message.
        }

        var message = string.IsNullOrWhiteSpace(error?.Message)
            ? $"Request failed ({(int)response.StatusCode} {response.ReasonPhrase})."
            : error!.Message;
        throw new InvalidOperationException(message);
    }
}
