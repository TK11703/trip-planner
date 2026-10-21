using Dapper;
using TripPlanner.Contracts.Trips;
using TripPlanner.Database.Connections;
using TripPlanner.Database.Sql;
using TripPlanner.Database.TripUpdates;

namespace TripPlanner.Database.TripSharing;

/// <summary>A caller's resolved access to a trip: the trip's owner id and the caller's access level.</summary>
public sealed record TripAccess(string OwnerUserId, TripAccessLevel AccessLevel);

/// <summary>Maps trip access levels to and from their stored text representation.</summary>
public static class TripAccessLevels
{
    public static TripAccessLevel Parse(string? value) => value switch
    {
        "owner" => TripAccessLevel.Owner,
        "collaborator" => TripAccessLevel.Collaborator,
        "viewer" => TripAccessLevel.Viewer,
        _ => TripAccessLevel.Viewer
    };

    /// <summary>Only viewer or collaborator can be persisted as a share; owner is implicit on the trip.</summary>
    public static string ToDbString(TripAccessLevel level) => level switch
    {
        TripAccessLevel.Collaborator => "collaborator",
        TripAccessLevel.Viewer => "viewer",
        _ => throw new ArgumentOutOfRangeException(nameof(level), level, "Only collaborator or viewer can be stored as a share.")
    };
}

public interface ITripSharingRepository
{
    Task<TripAccess?> GetAccessAsync(string userId, string? email, Guid tripId, CancellationToken ct);
    Task<IReadOnlyList<TripShareMember>> GetSharesAsync(Guid tripId, CancellationToken ct);
    Task<TripShareMember?> UpsertShareAsync(string ownerUserId, Guid tripId, UpsertTripShareRequest request, DateTimeOffset nowUtc, CancellationToken ct);
    Task<TripShareMember?> UpsertShareAsync(
        string ownerUserId, Guid tripId, UpsertTripShareRequest request, DateTimeOffset nowUtc, CancellationToken ct,
        TripUpdateActorContext? activityActor)
        => UpsertShareAsync(ownerUserId, tripId, request, nowUtc, ct);
    Task<TripShareMember?> UpdateAccessAsync(string ownerUserId, Guid tripId, string memberUserId, TripAccessLevel accessLevel, DateTimeOffset nowUtc, CancellationToken ct);
    Task<TripShareMember?> UpdateAccessAsync(
        string ownerUserId, Guid tripId, string memberUserId, TripAccessLevel accessLevel, DateTimeOffset nowUtc, CancellationToken ct,
        TripUpdateActorContext? activityActor)
        => UpdateAccessAsync(ownerUserId, tripId, memberUserId, accessLevel, nowUtc, ct);
    Task<int> DeleteShareAsync(string ownerUserId, Guid tripId, string memberUserId, CancellationToken ct);
    Task<int> DeleteShareAsync(
        string ownerUserId, Guid tripId, string memberUserId, CancellationToken ct,
        TripUpdateActorContext? activityActor, DateTimeOffset? recordedAtUtc)
        => DeleteShareAsync(ownerUserId, tripId, memberUserId, ct);
}

public sealed class TripSharingRepository : ITripSharingRepository
{
    private readonly IPostgresConnectionFactory _factory;
    private readonly ISqlFileProvider _sql;
    private readonly TripUpdateWriter _updates;
    public TripSharingRepository(IPostgresConnectionFactory factory, ISqlFileProvider sql)
    { _factory = factory; _sql = sql; _updates = new TripUpdateWriter(sql); }

    Task<TripShareMember?> ITripSharingRepository.UpsertShareAsync(
        string ownerUserId, Guid tripId, UpsertTripShareRequest request, DateTimeOffset nowUtc, CancellationToken ct)
        => UpsertShareAsync(ownerUserId, tripId, request, nowUtc, ct, null);

    Task<TripShareMember?> ITripSharingRepository.UpdateAccessAsync(
        string ownerUserId, Guid tripId, string memberUserId, TripAccessLevel accessLevel, DateTimeOffset nowUtc, CancellationToken ct)
        => UpdateAccessAsync(ownerUserId, tripId, memberUserId, accessLevel, nowUtc, ct, null);

    Task<int> ITripSharingRepository.DeleteShareAsync(
        string ownerUserId, Guid tripId, string memberUserId, CancellationToken ct)
        => DeleteShareAsync(ownerUserId, tripId, memberUserId, ct, null, null);

    public async Task<TripAccess?> GetAccessAsync(string userId, string? email, Guid tripId, CancellationToken ct)
    {
        await using var conn = await _factory.CreateOpenConnectionAsync(ct);
        var query = _sql.Get("Queries/TripSharing/GetTripAccess.sql");
        var row = await conn.QuerySingleOrDefaultAsync<AccessRow>(new CommandDefinition(query, new { OwnerUserId = userId, CallerEmail = email, TripId = tripId }, cancellationToken: ct));
        return row is null ? null : new TripAccess(row.OwnerUserId, TripAccessLevels.Parse(row.AccessLevel));
    }

    public async Task<IReadOnlyList<TripShareMember>> GetSharesAsync(Guid tripId, CancellationToken ct)
    {
        await using var conn = await _factory.CreateOpenConnectionAsync(ct);
        var query = _sql.Get("Queries/TripSharing/GetTripShares.sql");
        var rows = await conn.QueryAsync<ShareRow>(new CommandDefinition(query, new { TripId = tripId }, cancellationToken: ct));
        return rows.Select(Map).ToArray();
    }

    public async Task<TripShareMember?> UpsertShareAsync(
        string ownerUserId,
        Guid tripId,
        UpsertTripShareRequest request,
        DateTimeOffset nowUtc,
        CancellationToken ct,
        TripUpdateActorContext? activityActor = null)
    {
        await using var conn = await _factory.CreateOpenConnectionAsync(ct);
        await using var transaction = await conn.BeginTransactionAsync(ct);
        var actor = activityActor ?? new TripUpdateActorContext(ownerUserId, null, null);
        try
        {
            var trip = await _updates.LockTripForMutationAsync(conn, transaction, ownerUserId, tripId, actor, ct);
            if (trip is null || actor.ActorUserId != ownerUserId)
            {
                await transaction.RollbackAsync(ct);
                return null;
            }
            var existing = (await LoadSharesAsync(conn, transaction, tripId, ct))
                .FirstOrDefault(share => string.Equals(share.UserId, request.UserId, StringComparison.OrdinalIgnoreCase));
            var cmd = _sql.Get("Commands/TripSharing/UpsertTripShare.sql");
            var row = await conn.QuerySingleOrDefaultAsync<ShareRow>(new CommandDefinition(cmd, new
            {
                TripShareId = Guid.NewGuid(),
                TripId = tripId,
                MemberUserId = request.UserId,
                MemberDisplayName = request.DisplayName,
                MemberEmail = request.Email,
                AccessLevel = TripAccessLevels.ToDbString(request.AccessLevel),
                OwnerUserId = ownerUserId,
                NowUtc = nowUtc
            }, transaction, cancellationToken: ct));
            if (row is null)
            {
                await transaction.RollbackAsync(ct);
                return null;
            }
            var newAccess = TripAccessLevels.ToDbString(request.AccessLevel);
            var accessChanged = existing is not null && existing.AccessLevel != newAccess;
            var displayNameChanged = existing is not null
                && !string.Equals(existing.DisplayName, request.DisplayName, StringComparison.Ordinal);
            if (existing is null || accessChanged || displayNameChanged)
            {
                var operation = existing is null ? "share.added" : "share.updated";
                var message = existing is null
                    ? "Added a traveler to this trip."
                    : accessChanged
                        ? "Changed a traveler's trip access."
                        : "Updated a traveler's trip sharing details.";
                await _updates.AppendAsync(conn, transaction, new(
                    tripId, "share", operation, "trip", tripId,
                    TripUpdateWriter.SafeTitle(trip.Name, "Trip"), message, actor,
                    nowUtc.ToUniversalTime()), ct);
            }
            await transaction.CommitAsync(ct);
            return Map(row);
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    public async Task<TripShareMember?> UpdateAccessAsync(
        string ownerUserId,
        Guid tripId,
        string memberUserId,
        TripAccessLevel accessLevel,
        DateTimeOffset nowUtc,
        CancellationToken ct,
        TripUpdateActorContext? activityActor = null)
    {
        await using var conn = await _factory.CreateOpenConnectionAsync(ct);
        await using var transaction = await conn.BeginTransactionAsync(ct);
        var actor = activityActor ?? new TripUpdateActorContext(ownerUserId, null, null);
        try
        {
            var trip = await _updates.LockTripForMutationAsync(conn, transaction, ownerUserId, tripId, actor, ct);
            if (trip is null || actor.ActorUserId != ownerUserId)
            {
                await transaction.RollbackAsync(ct);
                return null;
            }
            var existing = (await LoadSharesAsync(conn, transaction, tripId, ct))
                .FirstOrDefault(share => string.Equals(share.UserId, memberUserId, StringComparison.OrdinalIgnoreCase));
            if (existing is null)
            {
                await transaction.RollbackAsync(ct);
                return null;
            }
            var desiredAccess = TripAccessLevels.ToDbString(accessLevel);
            if (existing.AccessLevel == desiredAccess)
            {
                await transaction.CommitAsync(ct);
                return Map(existing);
            }
            var cmd = _sql.Get("Commands/TripSharing/UpdateTripShareAccess.sql");
            var row = await conn.QuerySingleOrDefaultAsync<ShareRow>(new CommandDefinition(cmd, new
            {
                TripId = tripId,
                MemberUserId = memberUserId,
                AccessLevel = desiredAccess,
                OwnerUserId = ownerUserId,
                NowUtc = nowUtc
            }, transaction, cancellationToken: ct));
            if (row is null)
            {
                await transaction.RollbackAsync(ct);
                return null;
            }
            await _updates.AppendAsync(conn, transaction, new(
                tripId, "share", "share.updated", "trip", tripId,
                TripUpdateWriter.SafeTitle(trip.Name, "Trip"),
                "Changed a traveler's trip access.", actor, nowUtc.ToUniversalTime()), ct);
            await transaction.CommitAsync(ct);
            return Map(row);
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    public async Task<int> DeleteShareAsync(
        string ownerUserId,
        Guid tripId,
        string memberUserId,
        CancellationToken ct,
        TripUpdateActorContext? activityActor = null,
        DateTimeOffset? recordedAtUtc = null)
    {
        await using var conn = await _factory.CreateOpenConnectionAsync(ct);
        await using var transaction = await conn.BeginTransactionAsync(ct);
        var actor = activityActor ?? new TripUpdateActorContext(ownerUserId, null, null);
        try
        {
            var trip = await _updates.LockTripForMutationAsync(conn, transaction, ownerUserId, tripId, actor, ct);
            if (trip is null || actor.ActorUserId != ownerUserId)
            {
                await transaction.RollbackAsync(ct);
                return 0;
            }
            var cmd = _sql.Get("Commands/TripSharing/DeleteTripShare.sql");
            var affected = await conn.ExecuteAsync(new CommandDefinition(cmd, new
            {
                TripId = tripId,
                MemberUserId = memberUserId,
                OwnerUserId = ownerUserId
            }, transaction, cancellationToken: ct));
            if (affected > 0)
            {
                await _updates.AppendAsync(conn, transaction, new(
                    tripId, "share", "share.removed", "trip", tripId,
                    TripUpdateWriter.SafeTitle(trip.Name, "Trip"),
                    "Removed a traveler's access to this trip.", actor,
                    (recordedAtUtc ?? DateTimeOffset.UtcNow).ToUniversalTime()), ct);
            }
            await transaction.CommitAsync(ct);
            return affected;
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    private async Task<IReadOnlyList<ShareRow>> LoadSharesAsync(
        System.Data.Common.DbConnection connection,
        System.Data.Common.DbTransaction transaction,
        Guid tripId,
        CancellationToken ct)
    {
        var query = _sql.Get("Queries/TripSharing/GetTripShares.sql");
        return (await connection.QueryAsync<ShareRow>(new CommandDefinition(
            query, new { TripId = tripId }, transaction, cancellationToken: ct))).ToArray();
    }

    private static TripShareMember Map(ShareRow row)
        => new(row.UserId, row.DisplayName, row.Email, TripAccessLevels.Parse(row.AccessLevel), row.UpdatedAtUtc);

    private sealed record AccessRow(string OwnerUserId, string AccessLevel);
    private sealed record ShareRow(string UserId, string? DisplayName, string? Email, string AccessLevel, DateTimeOffset UpdatedAtUtc);
}
