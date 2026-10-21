using Dapper;
using TripPlanner.Contracts.Trips;
using TripPlanner.Database.Connections;
using TripPlanner.Database.Sql;
using TripPlanner.Database.TripUpdates;

namespace TripPlanner.Database.Trips;

public interface ITripCommandRepository
{
    Task<Guid> InsertAsync(string ownerUserId, CreateTripRequest request, DateTimeOffset nowUtc, CancellationToken cancellationToken);
    Task<Guid> InsertAsync(
        string ownerUserId, CreateTripRequest request, DateTimeOffset nowUtc, CancellationToken cancellationToken,
        TripUpdateActorContext? activityActor)
        => InsertAsync(ownerUserId, request, nowUtc, cancellationToken);
    Task<int> UpdateAsync(string ownerUserId, Guid tripId, UpdateTripRequest request, CancellationToken cancellationToken);
    Task<int> UpdateAsync(
        string ownerUserId, Guid tripId, UpdateTripRequest request, CancellationToken cancellationToken,
        TripUpdateActorContext? activityActor, DateTimeOffset? recordedAtUtc)
        => UpdateAsync(ownerUserId, tripId, request, cancellationToken);
    Task<int> DeleteAsync(string ownerUserId, Guid tripId, CancellationToken cancellationToken);
    Task<int> DeleteAsync(
        string ownerUserId, Guid tripId, CancellationToken cancellationToken, TripUpdateActorContext? activityActor)
        => DeleteAsync(ownerUserId, tripId, cancellationToken);
}

public sealed class TripCommandRepository : ITripCommandRepository
{
    private readonly IPostgresConnectionFactory _factory;
    private readonly ISqlFileProvider _sql;
    private readonly TripUpdateWriter _updates;
    public TripCommandRepository(IPostgresConnectionFactory factory, ISqlFileProvider sql)
    { _factory = factory; _sql = sql; _updates = new TripUpdateWriter(sql); }

    Task<Guid> ITripCommandRepository.InsertAsync(
        string ownerUserId, CreateTripRequest request, DateTimeOffset nowUtc, CancellationToken cancellationToken)
        => InsertAsync(ownerUserId, request, nowUtc, cancellationToken, null);

    Task<int> ITripCommandRepository.UpdateAsync(
        string ownerUserId, Guid tripId, UpdateTripRequest request, CancellationToken cancellationToken)
        => UpdateAsync(ownerUserId, tripId, request, cancellationToken, null, null);

    Task<int> ITripCommandRepository.DeleteAsync(
        string ownerUserId, Guid tripId, CancellationToken cancellationToken)
        => DeleteAsync(ownerUserId, tripId, cancellationToken, null);

    public async Task<Guid> InsertAsync(
        string ownerUserId,
        CreateTripRequest request,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken,
        TripUpdateActorContext? activityActor = null)
    {
        await using var conn = await _factory.CreateOpenConnectionAsync(cancellationToken);
        await using var transaction = await conn.BeginTransactionAsync(cancellationToken);
        var cmd = _sql.Get("Commands/Trips/InsertTrip.sql");
        var tripId = Guid.NewGuid();
        try
        {
            await conn.ExecuteScalarAsync<Guid>(new CommandDefinition(cmd, new
            {
                TripId = tripId,
                OwnerUserId = ownerUserId,
                request.Name,
                request.Description,
                request.StartDate,
                request.EndDate,
                CreatedAtUtc = nowUtc
            }, transaction, cancellationToken: cancellationToken));
            var actor = activityActor ?? new TripUpdateActorContext(ownerUserId, null, null);
            await _updates.AppendAsync(conn, transaction, new(
                tripId, "audit", "trip.created", "trip", tripId,
                TripUpdateWriter.SafeTitle(request.Name, "Trip"),
                "Created the trip.", actor, nowUtc.ToUniversalTime()), cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return tripId;
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    public async Task<int> UpdateAsync(
        string ownerUserId,
        Guid tripId,
        UpdateTripRequest request,
        CancellationToken cancellationToken,
        TripUpdateActorContext? activityActor = null,
        DateTimeOffset? recordedAtUtc = null)
    {
        await using var conn = await _factory.CreateOpenConnectionAsync(cancellationToken);
        await using var transaction = await conn.BeginTransactionAsync(cancellationToken);
        var actor = activityActor ?? new TripUpdateActorContext(ownerUserId, null, null);
        try
        {
            var before = await _updates.LockTripForMutationAsync(conn, transaction, ownerUserId, tripId, actor, cancellationToken);
            if (before is null)
            {
                await transaction.RollbackAsync(cancellationToken);
                return 0;
            }

            var cmd = _sql.Get("Commands/Trips/UpdateTrip.sql");
            var affected = await conn.ExecuteAsync(new CommandDefinition(cmd, new
            {
                TripId = tripId,
                OwnerUserId = ownerUserId,
                request.Name,
                request.Description,
                request.StartDate,
                request.EndDate
            }, transaction, cancellationToken: cancellationToken));
            var changed = before.Name != request.Name
                || before.Description != request.Description
                || before.StartDate != request.StartDate
                || before.EndDate != request.EndDate;
            if (affected > 0 && changed)
            {
                await _updates.AppendAsync(conn, transaction, new(
                    tripId, "audit", "trip.updated", "trip", tripId,
                    TripUpdateWriter.SafeTitle(request.Name, before.Name),
                    "Updated trip details.", actor, (recordedAtUtc ?? DateTimeOffset.UtcNow).ToUniversalTime()), cancellationToken);
            }
            await transaction.CommitAsync(cancellationToken);
            return affected;
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    public async Task<int> DeleteAsync(
        string ownerUserId,
        Guid tripId,
        CancellationToken cancellationToken,
        TripUpdateActorContext? activityActor = null)
    {
        await using var conn = await _factory.CreateOpenConnectionAsync(cancellationToken);
        await using var transaction = await conn.BeginTransactionAsync(cancellationToken);
        var actor = activityActor ?? new TripUpdateActorContext(ownerUserId, null, null);
        try
        {
            var before = await _updates.LockTripForMutationAsync(conn, transaction, ownerUserId, tripId, actor, cancellationToken);
            if (before is null || actor.ActorUserId != ownerUserId)
            {
                await transaction.RollbackAsync(cancellationToken);
                return 0;
            }
            var cmd = _sql.Get("Commands/Trips/DeleteTrip.sql");
            var affected = await conn.ExecuteAsync(new CommandDefinition(cmd, new
            {
                TripId = tripId,
                OwnerUserId = ownerUserId
            }, transaction, cancellationToken: cancellationToken));
            await transaction.CommitAsync(cancellationToken);
            return affected;
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }
}
