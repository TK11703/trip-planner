using Dapper;
using TripPlanner.Contracts.Trips;
using TripPlanner.Database.Connections;
using TripPlanner.Database.Sql;
using TripPlanner.Database.TripSharing;

namespace TripPlanner.Database.Trips;

public interface ITripReadRepository
{
    Task<TripListResponse> GetPageAsync(string ownerUserId, string? callerEmail, int page, int pageSize, CancellationToken cancellationToken);
    Task<TripListResponse> GetScopedPageAsync(string ownerUserId, string? callerEmail, TripListScope scope, int page, int pageSize, CancellationToken cancellationToken);
    Task<TripListResponse> GetFilteredPageAsync(
        string ownerUserId,
        string? callerEmail,
        TripListScope scope,
        string? search,
        DateOnly? dateFrom,
        DateOnly? dateTo,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
        => scope == TripListScope.Accessible
            ? GetPageAsync(ownerUserId, callerEmail, page, pageSize, cancellationToken)
            : GetScopedPageAsync(ownerUserId, callerEmail, scope, page, pageSize, cancellationToken);
    Task<IReadOnlyList<TripSummary>> GetRecentAsync(string ownerUserId, int limit, CancellationToken cancellationToken);
    Task<TripDetail?> GetDetailAsync(string ownerUserId, Guid tripId, CancellationToken cancellationToken);
}

public sealed class TripReadRepository : ITripReadRepository
{
    private readonly IPostgresConnectionFactory _factory;
    private readonly ISqlFileProvider _sql;
    public TripReadRepository(IPostgresConnectionFactory factory, ISqlFileProvider sql)
    { _factory = factory; _sql = sql; }

    public async Task<TripListResponse> GetPageAsync(string ownerUserId, string? callerEmail, int page, int pageSize, CancellationToken cancellationToken)
    {
        await using var conn = await _factory.CreateOpenConnectionAsync(cancellationToken);
        var query = _sql.Get("Queries/Trips/GetTripsPage.sql");
        var offset = (page - 1) * pageSize;
        var rows = (await conn.QueryAsync<TripSummaryPageRow>(new CommandDefinition(query, new { OwnerUserId = ownerUserId, CallerEmail = callerEmail, Limit = pageSize, Offset = offset }, cancellationToken: cancellationToken))).ToArray();
        var total = rows.FirstOrDefault()?.TotalCount ?? 0;
        var trips = rows.Select(r => new TripSummary(r.TripId, r.Name, r.StartDate, r.EndDate, r.UpdatedAtUtc, r.ItemCount, TripAccessLevels.Parse(r.AccessLevel), r.IsOwner, r.Description)).ToArray();
        return new TripListResponse(trips, page, pageSize, total);
    }

    public async Task<TripListResponse> GetScopedPageAsync(string ownerUserId, string? callerEmail, TripListScope scope, int page, int pageSize, CancellationToken cancellationToken)
    {
        if (scope == TripListScope.Accessible)
            return await GetPageAsync(ownerUserId, callerEmail, page, pageSize, cancellationToken);

        await using var conn = await _factory.CreateOpenConnectionAsync(cancellationToken);
        var query = _sql.Get("Queries/Trips/GetScopedTripsPage.sql");
        var offset = ((long)page - 1L) * pageSize;
        var rows = (await conn.QueryAsync<ScopedTripSummaryPageRow>(new CommandDefinition(
            query,
            new
            {
                OwnerUserId = ownerUserId,
                CallerEmail = callerEmail,
                Scope = scope == TripListScope.Owned ? "owned" : "shared",
                Limit = pageSize,
                Offset = offset
            },
            cancellationToken: cancellationToken))).ToArray();

        var total = rows.FirstOrDefault()?.TotalCount ?? 0;
        var trips = rows
            .Where(row => row.TripId.HasValue)
            .Select(row => new TripSummary(
                row.TripId!.Value,
                row.Name!,
                row.StartDate!.Value,
                row.EndDate!.Value,
                row.UpdatedAtUtc!.Value,
                row.ItemCount!.Value,
                TripAccessLevels.Parse(row.AccessLevel!),
                row.IsOwner!.Value,
                row.Description))
            .ToArray();
        return new TripListResponse(trips, page, pageSize, total);
    }

    public async Task<TripListResponse> GetFilteredPageAsync(
        string ownerUserId,
        string? callerEmail,
        TripListScope scope,
        string? search,
        DateOnly? dateFrom,
        DateOnly? dateTo,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        await using var conn = await _factory.CreateOpenConnectionAsync(cancellationToken);
        var query = _sql.Get("Queries/Trips/GetFilteredTripsPage.sql");
        var offset = ((long)page - 1L) * pageSize;
        var escapedSearch = string.IsNullOrWhiteSpace(search)
            ? null
            : search.Trim().Replace("\\", "\\\\", StringComparison.Ordinal)
                .Replace("%", "\\%", StringComparison.Ordinal)
                .Replace("_", "\\_", StringComparison.Ordinal);
        var rows = (await conn.QueryAsync<ScopedTripSummaryPageRow>(new CommandDefinition(
            query,
            new
            {
                OwnerUserId = ownerUserId,
                CallerEmail = callerEmail,
                Scope = scope switch
                {
                    TripListScope.Owned => "owned",
                    TripListScope.Shared => "shared",
                    _ => "accessible"
                },
                Search = escapedSearch,
                DateFrom = dateFrom,
                DateTo = dateTo,
                Limit = pageSize,
                Offset = offset
            },
            cancellationToken: cancellationToken))).ToArray();

        var total = rows.FirstOrDefault()?.TotalCount ?? 0;
        var trips = rows
            .Where(row => row.TripId.HasValue)
            .Select(row => new TripSummary(
                row.TripId!.Value,
                row.Name!,
                row.StartDate!.Value,
                row.EndDate!.Value,
                row.UpdatedAtUtc!.Value,
                row.ItemCount!.Value,
                TripAccessLevels.Parse(row.AccessLevel!),
                row.IsOwner!.Value,
                row.Description))
            .ToArray();
        return new TripListResponse(trips, page, pageSize, total);
    }

    public async Task<IReadOnlyList<TripSummary>> GetRecentAsync(string ownerUserId, int limit, CancellationToken cancellationToken)
    {
        await using var conn = await _factory.CreateOpenConnectionAsync(cancellationToken);
        var query = _sql.Get("Queries/Trips/GetRecentTrips.sql");
        var rows = await conn.QueryAsync<TripSummaryRow>(new CommandDefinition(query, new { OwnerUserId = ownerUserId, Limit = limit }, cancellationToken: cancellationToken));
        return rows.Select(r => new TripSummary(r.TripId, r.Name, r.StartDate, r.EndDate, r.UpdatedAtUtc, r.ItemCount, Description: r.Description)).ToArray();
    }

    public async Task<TripDetail?> GetDetailAsync(string ownerUserId, Guid tripId, CancellationToken cancellationToken)
    {
        await using var conn = await _factory.CreateOpenConnectionAsync(cancellationToken);
        var query = _sql.Get("Queries/Trips/GetTripDetail.sql");
        var row = await conn.QuerySingleOrDefaultAsync<TripDetailRow>(new CommandDefinition(query, new { OwnerUserId = ownerUserId, TripId = tripId }, cancellationToken: cancellationToken));
        if (row is null) return null;
        // Legs and tracked items are loaded by the API endpoint via TripItemRepository; trip-only detail returns empty collections.
        return new TripDetail(row.TripId, row.Name, row.Description, row.StartDate, row.EndDate, row.CreatedAtUtc, row.UpdatedAtUtc,
            Array.Empty<TripLegDto>(), Array.Empty<TrackedItemDto>(), CurrencyCode: row.CurrencyCode);
    }

    private sealed record TripSummaryRow(Guid TripId, string Name, string? Description, DateOnly StartDate, DateOnly EndDate, DateTimeOffset UpdatedAtUtc, int ItemCount);
    private sealed record TripSummaryPageRow(Guid TripId, string Name, string? Description, DateOnly StartDate, DateOnly EndDate, DateTimeOffset UpdatedAtUtc, int ItemCount, string AccessLevel, bool IsOwner, int TotalCount);
    private sealed record ScopedTripSummaryPageRow(Guid? TripId, string? Name, string? Description, DateOnly? StartDate, DateOnly? EndDate, DateTimeOffset? UpdatedAtUtc, int? ItemCount, string? AccessLevel, bool? IsOwner, int TotalCount);
    private sealed record TripDetailRow(Guid TripId, string Name, string? Description, DateOnly StartDate, DateOnly EndDate, string CurrencyCode, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc);
}
