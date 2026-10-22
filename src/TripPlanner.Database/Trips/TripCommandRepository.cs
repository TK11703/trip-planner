using Dapper;
using TripPlanner.Contracts.Currencies;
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
    Task<TripUpdateResult> UpdateAsync(string ownerUserId, Guid tripId, UpdateTripRequest request, CancellationToken cancellationToken);
    Task<TripUpdateResult> UpdateAsync(
        string ownerUserId, Guid tripId, UpdateTripRequest request, CancellationToken cancellationToken,
        TripUpdateActorContext? activityActor, DateTimeOffset? recordedAtUtc)
        => UpdateAsync(ownerUserId, tripId, request, cancellationToken);
    Task<int> DeleteAsync(string ownerUserId, Guid tripId, CancellationToken cancellationToken);
    Task<int> DeleteAsync(
        string ownerUserId, Guid tripId, CancellationToken cancellationToken, TripUpdateActorContext? activityActor)
        => DeleteAsync(ownerUserId, tripId, cancellationToken);
}

public sealed record TripUpdateResult(int AffectedRows, bool RequiresCurrencyConfirmation, string? CurrencyCode);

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

    Task<TripUpdateResult> ITripCommandRepository.UpdateAsync(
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
                CurrencyCode = request.CurrencyCode is not null && CurrencyCatalog.TryGet(request.CurrencyCode, out var currency)
                    ? currency!.Code
                    : request.CurrencyCode,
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

    public async Task<TripUpdateResult> UpdateAsync(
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
                return new TripUpdateResult(0, false, null);
            }

            var requestedCurrency = request.CurrencyCode is not null
                && CurrencyCatalog.TryGet(request.CurrencyCode, out var currency)
                    ? currency!.Code
                    : request.CurrencyCode;
            var currencyChanged = requestedCurrency is not null
                && !string.Equals(requestedCurrency, before.CurrencyCode, StringComparison.Ordinal);
            if (currencyChanged)
            {
                var hasCosts = await conn.ExecuteScalarAsync<bool>(new CommandDefinition(
                    _sql.Get("Queries/Trips/TripHasCosts.sql"),
                    new { TripId = tripId },
                    transaction,
                    cancellationToken: cancellationToken));
                if (hasCosts && !request.ConfirmCurrencyChangeWithCosts)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return new TripUpdateResult(0, true, before.CurrencyCode);
                }
            }

            var cmd = _sql.Get("Commands/Trips/UpdateTrip.sql");
            var affected = await conn.ExecuteAsync(new CommandDefinition(cmd, new
            {
                TripId = tripId,
                OwnerUserId = ownerUserId,
                request.Name,
                request.Description,
                request.StartDate,
                request.EndDate,
                CurrencyCode = requestedCurrency
            }, transaction, cancellationToken: cancellationToken));
            var changed = before.Name != request.Name
                || before.Description != request.Description
                || before.StartDate != request.StartDate
                || before.EndDate != request.EndDate
                || currencyChanged;
            if (affected > 0 && changed)
            {
                await _updates.AppendAsync(conn, transaction, new(
                    tripId, "audit", "trip.updated", "trip", tripId,
                    TripUpdateWriter.SafeTitle(request.Name, before.Name),
                    "Updated trip details.", actor, (recordedAtUtc ?? DateTimeOffset.UtcNow).ToUniversalTime()), cancellationToken);
            }
            await transaction.CommitAsync(cancellationToken);
            return new TripUpdateResult(affected, false, requestedCurrency ?? before.CurrencyCode);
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
