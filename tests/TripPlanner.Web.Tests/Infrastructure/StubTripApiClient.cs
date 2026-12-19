using TripPlanner.Contracts.Timeline;
using TripPlanner.Contracts.TripItems;
using TripPlanner.Contracts.Trips;
using TripPlanner.Web.Features.Trips;

namespace TripPlanner.Web.Tests.Infrastructure;

/// <summary>
/// Minimal ITripApiClient stub for component tests. Returns an optional recent-trip
/// list and safe defaults for everything else.
/// </summary>
public sealed class StubTripApiClient : ITripApiClient
{
    private readonly IReadOnlyList<TripSummary> _recent;

    public StubTripApiClient(IReadOnlyList<TripSummary>? recent = null) => _recent = recent ?? Array.Empty<TripSummary>();

    /// <summary>
    /// Trip details served by <see cref="GetDetailAsync"/>, keyed by trip. Lets a test give the
    /// draft edit modal a trip whose legs it can offer.
    /// </summary>
    public Dictionary<Guid, TripDetail> Details { get; } = new();

    /// <summary>
    /// When set, <see cref="GetRecentAsync"/> throws it instead of returning trips.
    /// </summary>
    public Exception? RecentFailure { get; set; }

    /// <summary>
    /// When set, <see cref="GetDetailAsync"/> throws it instead of returning a trip.
    /// </summary>
    public Exception? DetailFailure { get; set; }
    public Exception? TripListFailure { get; set; }
    public TripListResponse? TripListResponseOverride { get; set; }
    public Func<int, int, CancellationToken, Task<TripListResponse>>? TripListHandler { get; set; }

    public Func<Task>? LegMutation { get; set; }
    public Func<Task>? ItemMutation { get; set; }
    public Func<Task<CreateTripResponse>>? TripMutation { get; set; }
    public int MapRequestCount { get; private set; }
    public int OwnedRequestCount { get; private set; }
    public int SharedRequestCount { get; private set; }
    public int FilteredRequestCount { get; private set; }
    public TripListScope? RequestedScope { get; private set; }
    public int? RequestedPage { get; private set; }
    public int? RequestedPageSize { get; private set; }
    public string? RequestedSearch { get; private set; }
    public DateOnly? RequestedDateFrom { get; private set; }
    public DateOnly? RequestedDateTo { get; private set; }
    public TripMapResponse MapResponse { get; set; } = new(Array.Empty<TripMapLocation>());

    public Task<TripListResponse> GetTripsAsync(int page = 1, int pageSize = 12, CancellationToken ct = default)
        => TripListHandler?.Invoke(page, pageSize, ct)
            ?? (TripListFailure is not null
                ? Task.FromException<TripListResponse>(TripListFailure)
                : Task.FromResult(TripListResponseOverride ?? new TripListResponse(_recent, page, pageSize, _recent.Count)));
    public Task<TripListResponse> GetOwnedTripsAsync(int page = 1, int pageSize = 12, CancellationToken ct = default)
    {
        OwnedRequestCount++;
        return GetTripsAsync(page, pageSize, ct);
    }
    public Task<TripListResponse> GetSharedTripsAsync(int page = 1, int pageSize = 12, CancellationToken ct = default)
    {
        SharedRequestCount++;
        return GetTripsAsync(page, pageSize, ct);
    }
    public Task<TripListResponse> GetFilteredTripsAsync(TripListScope scope, int page, int pageSize, string? search, DateOnly? dateFrom, DateOnly? dateTo, CancellationToken ct = default)
    {
        FilteredRequestCount++;
        RequestedScope = scope;
        RequestedPage = page;
        RequestedPageSize = pageSize;
        RequestedSearch = search;
        RequestedDateFrom = dateFrom;
        RequestedDateTo = dateTo;
        return scope == TripListScope.Shared
            ? GetSharedTripsAsync(page, pageSize, ct)
            : GetOwnedTripsAsync(page, pageSize, ct);
    }
    public Task<IReadOnlyList<TripSummary>> GetRecentAsync(int? limit = null, CancellationToken ct = default) => RecentFailure is null
        ? Task.FromResult(_recent)
        : Task.FromException<IReadOnlyList<TripSummary>>(RecentFailure);
    public Task<TripDetail?> GetDetailAsync(Guid tripId, CancellationToken ct = default) => DetailFailure is not null
        ? Task.FromException<TripDetail?>(DetailFailure)
        : Task.FromResult(Details.TryGetValue(tripId, out var detail) ? detail : null);
    public Task<CreateTripResponse> CreateAsync(CreateTripRequest request, CancellationToken ct = default) => TripMutation?.Invoke() ?? throw new NotSupportedException();
    public Task<CreateTripResponse> UpdateAsync(Guid tripId, UpdateTripRequest request, CancellationToken ct = default) => TripMutation?.Invoke() ?? throw new NotSupportedException();
    public Task DeleteTripAsync(Guid tripId, CancellationToken ct = default) => throw new NotSupportedException();
    public Task CreateLegAsync(Guid tripId, CreateTripLegRequest request, CancellationToken ct = default) => throw new NotSupportedException();
    public Task UpdateLegAsync(Guid tripId, Guid tripLegId, UpdateTripLegRequest request, CancellationToken ct = default) => LegMutation?.Invoke() ?? throw new NotSupportedException();
    public Task DeleteLegAsync(Guid tripId, Guid tripLegId, CancellationToken ct = default) => LegMutation?.Invoke() ?? throw new NotSupportedException();
    public Task<TripLegDefaultsResponse?> GetLegDefaultsAsync(Guid tripId, CancellationToken ct = default) => Task.FromResult<TripLegDefaultsResponse?>(null);
    public Task CreateItemAsync(Guid tripId, CreateTrackedItemRequest request, CancellationToken ct = default) => throw new NotSupportedException();
    public List<(Guid TripId, Guid TrackedItemId, UpdateTrackedItemRequest Request)> ItemUpdates { get; } = [];
    public Task UpdateItemAsync(Guid tripId, Guid trackedItemId, UpdateTrackedItemRequest request, CancellationToken ct = default)
    {
        ItemUpdates.Add((tripId, trackedItemId, request));
        return ItemMutation?.Invoke() ?? throw new NotSupportedException();
    }
    public Task DeleteItemAsync(Guid tripId, Guid trackedItemId, CancellationToken ct = default) => ItemMutation?.Invoke() ?? throw new NotSupportedException();
    public Task<TripTimelineResponse?> GetTimelineAsync(Guid tripId, CancellationToken ct = default) => Task.FromResult<TripTimelineResponse?>(null);
    public Task<IReadOnlyList<TripShareMember>> GetSharesAsync(Guid tripId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<TripShareMember>>(Array.Empty<TripShareMember>());
    public Task<IReadOnlyList<DirectoryUserResult>> SearchDirectoryUsersAsync(Guid tripId, string query, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<DirectoryUserResult>>(Array.Empty<DirectoryUserResult>());
    public Task<TripShareMember> UpsertShareAsync(Guid tripId, UpsertTripShareRequest request, CancellationToken ct = default) => throw new NotSupportedException();
    public Task<TripShareMember> UpdateShareAccessAsync(Guid tripId, string userId, UpdateTripShareAccessRequest request, CancellationToken ct = default) => throw new NotSupportedException();
    public Task RemoveShareAsync(Guid tripId, string userId, CancellationToken ct = default) => Task.CompletedTask;
    public Task<IReadOnlyList<TripPlanner.Contracts.Places.PlaceSuggestion>> SuggestPlacesAsync(string query, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<TripPlanner.Contracts.Places.PlaceSuggestion>>(Array.Empty<TripPlanner.Contracts.Places.PlaceSuggestion>());
    public Task<TripMapResponse> GetTripMapAsync(Guid tripId, CancellationToken ct = default)
    {
        MapRequestCount++;
        return Task.FromResult(MapResponse);
    }
}
