using Dapper;
using Npgsql;
using TripPlanner.Contracts.Common;
using TripPlanner.Contracts.Trips;
using TripPlanner.Contracts.TripItems;
using TripPlanner.Contracts.TripUpdates;
using TripPlanner.Database.Connections;
using TripPlanner.Database.Sql;
using TripPlanner.Database.EmailIngestion;
using TripPlanner.Database.TripUpdates;

namespace TripPlanner.Database.TripItems;

/// <summary>
/// Raised when the database refuses a write that would put an item on a leg the traveler cannot
/// stop on. The application checks this first and reports it politely; this exception is the
/// backstop for the case where two requests interleave and only the database can see the conflict.
/// </summary>
public sealed class TripLegItemEligibilityException : Exception
{
    public const string ConstraintName = "trip_legs_item_eligibility";

    public TripLegItemEligibilityException(string message, Exception inner) : base(message, inner) { }
}

public sealed class TripDraftCurrencyMismatchException : Exception { }

public interface ITripItemRepository
{
    Task<IReadOnlyList<TripLegDto>> GetLegsAsync(string ownerUserId, Guid tripId, CancellationToken ct);
    Task<IReadOnlyList<TrackedItemDto>> GetTrackedItemsAsync(string ownerUserId, Guid tripId, CancellationToken ct);
    Task<TripLegDefaultsResponse?> GetLegDefaultsAsync(string ownerUserId, Guid tripId, CancellationToken ct);

    Task<Guid?> CreateLegAsync(string ownerUserId, Guid tripId, CreateTripLegRequest request, DateTimeOffset nowUtc, CancellationToken ct);
    Task<Guid?> CreateLegAsync(string ownerUserId, Guid tripId, CreateTripLegRequest request, DateTimeOffset nowUtc, CancellationToken ct, TripUpdateActorContext activityActor)
        => CreateLegAsync(ownerUserId, tripId, request, nowUtc, ct);
    Task<int> UpdateLegAsync(string ownerUserId, Guid tripId, Guid tripLegId, UpdateTripLegRequest request, CancellationToken ct);
    Task<int> UpdateLegAsync(string ownerUserId, Guid tripId, Guid tripLegId, UpdateTripLegRequest request, CancellationToken ct, TripUpdateActorContext activityActor, DateTimeOffset? recordedAtUtc)
        => UpdateLegAsync(ownerUserId, tripId, tripLegId, request, ct);
    Task<int> DeleteLegAsync(string ownerUserId, Guid tripId, Guid tripLegId, CancellationToken ct);
    Task<int> DeleteLegAsync(string ownerUserId, Guid tripId, Guid tripLegId, CancellationToken ct, TripUpdateActorContext activityActor, DateTimeOffset? recordedAtUtc)
        => DeleteLegAsync(ownerUserId, tripId, tripLegId, ct);

    Task<Guid?> CreateTrackedItemAsync(string ownerUserId, Guid tripId, CreateTrackedItemRequest request, DateTimeOffset nowUtc, CancellationToken ct);
    Task<Guid?> CreateTrackedItemAsync(string ownerUserId, Guid tripId, CreateTrackedItemRequest request, DateTimeOffset nowUtc, CancellationToken ct, TripUpdateActorContext activityActor)
        => CreateTrackedItemAsync(ownerUserId, tripId, request, nowUtc, ct);
    Task<int> UpdateTrackedItemAsync(string ownerUserId, Guid tripId, Guid trackedItemId, UpdateTrackedItemRequest request, CancellationToken ct);
    Task<int> UpdateTrackedItemAsync(string ownerUserId, Guid tripId, Guid trackedItemId, UpdateTrackedItemRequest request, CancellationToken ct, TripUpdateActorContext activityActor, DateTimeOffset? recordedAtUtc)
        => UpdateTrackedItemAsync(ownerUserId, tripId, trackedItemId, request, ct);
    Task<int> DeleteTrackedItemAsync(string ownerUserId, Guid tripId, Guid trackedItemId, CancellationToken ct);
    Task<int> DeleteTrackedItemAsync(string ownerUserId, Guid tripId, Guid trackedItemId, CancellationToken ct, TripUpdateActorContext activityActor, DateTimeOffset? recordedAtUtc)
        => DeleteTrackedItemAsync(ownerUserId, tripId, trackedItemId, ct);
    Task<int> CountItemsForLegAsync(string ownerUserId, Guid tripId, Guid tripLegId, CancellationToken ct);

    async Task<TripDraftConfirmationResult?> ConfirmTrackedItemFromDraftAsync(
        string ownerUserId, Guid tripId, Guid draftId, CreateTrackedItemRequest request,
        TripUpdateActorContext actor, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var id = await CreateTrackedItemAsync(ownerUserId, tripId, request, nowUtc, ct);
        return id is null ? null : new TripDraftConfirmationResult(tripId, id.Value, AlreadyConfirmed: false);
    }
    async Task<TripDraftConfirmationResult?> ConfirmLegFromDraftAsync(
        string ownerUserId, Guid tripId, Guid draftId, CreateTripLegRequest request,
        TripUpdateActorContext actor, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var id = await CreateLegAsync(ownerUserId, tripId, request, nowUtc, ct);
        return id is null ? null : new TripDraftConfirmationResult(tripId, id.Value, AlreadyConfirmed: false);
    }
}

public sealed record TripDraftConfirmationResult(Guid TripId, Guid EntityId, bool AlreadyConfirmed);

public sealed class TripItemRepository : ITripItemRepository
{
    internal const string ItemPlacementMessage = "Items cannot be assigned to a flight, train, bus, or boat leg.";

    private readonly IPostgresConnectionFactory _factory;
    private readonly ISqlFileProvider _sql;
    private readonly TripUpdateWriter _updates;
    public TripItemRepository(IPostgresConnectionFactory factory, ISqlFileProvider sql)
    {
        _factory = factory;
        _sql = sql;
        _updates = new TripUpdateWriter(sql);
    }

    private string LegSql(string section) => SqlSections.Extract(_sql.Get("Commands/TripLegs/UpsertAndDeleteTripLegs.sql"), section);
    private string ItemSql(string section) => SqlSections.Extract(_sql.Get("Commands/TrackedItems/UpsertAndDeleteTrackedItems.sql"), section);

    public async Task<TripLegDefaultsResponse?> GetLegDefaultsAsync(string ownerUserId, Guid tripId, CancellationToken ct)
    {
        await using var conn = await _factory.CreateOpenConnectionAsync(ct);
        var query = _sql.Get("Queries/TripLegs/GetTripLegDefaults.sql");
        return await conn.QuerySingleOrDefaultAsync<TripLegDefaultsResponse>(new CommandDefinition(query, new { OwnerUserId = ownerUserId, TripId = tripId }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<TripLegDto>> GetLegsAsync(string ownerUserId, Guid tripId, CancellationToken ct)
    {
        await using var conn = await _factory.CreateOpenConnectionAsync(ct);
        var rows = await conn.QueryAsync<TripLegDto>(new CommandDefinition(LegSql("SelectByTrip"), new { OwnerUserId = ownerUserId, TripId = tripId }, cancellationToken: ct));
        return rows.ToArray();
    }

    public async Task<IReadOnlyList<TrackedItemDto>> GetTrackedItemsAsync(string ownerUserId, Guid tripId, CancellationToken ct)
    {
        await using var conn = await _factory.CreateOpenConnectionAsync(ct);
        var rows = await conn.QueryAsync<TrackedItemDto>(new CommandDefinition(ItemSql("SelectByTrip"), new { OwnerUserId = ownerUserId, TripId = tripId }, cancellationToken: ct));
        return rows.ToArray();
    }

    public async Task<Guid?> CreateLegAsync(
        string ownerUserId,
        Guid tripId,
        CreateTripLegRequest request,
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
            if (trip is null) { await transaction.RollbackAsync(ct); return null; }
            var id = Guid.NewGuid();
            var shape = TripLegShape.Resolve(request);
            var rows = await conn.ExecuteAsync(new CommandDefinition(LegSql("Insert"), new
            {
                TripLegId = id, TripId = tripId, OwnerUserId = ownerUserId,
                request.Title, shape.Origin, shape.Destination,
                request.StartLocal, request.StartTimeZoneId, request.EndLocal, request.EndTimeZoneId,
                StartAt = ToInstant(request.StartLocal, request.StartTimeZoneId),
                EndAt = ToInstant(request.EndLocal, request.EndTimeZoneId),
                request.Notes,
                shape.LegKind, shape.TransportationMode, shape.TravelCost, shape.ConfirmationCode,
                SortOrder = 0, NowUtc = nowUtc
            }, transaction, cancellationToken: ct));
            if (rows == 0) { await transaction.RollbackAsync(ct); return null; }
            await _updates.AppendAsync(conn, transaction, new(
                tripId, "leg", "leg.created", "leg", id,
                TripUpdateWriter.SafeTitle(request.Title, "Trip leg"),
                "Added a trip leg.", actor, nowUtc.ToUniversalTime()), ct);
            await transaction.CommitAsync(ct);
            return id;
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    public async Task<int> UpdateLegAsync(
        string ownerUserId,
        Guid tripId,
        Guid tripLegId,
        UpdateTripLegRequest request,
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
            if (trip is null) { await transaction.RollbackAsync(ct); return 0; }
            var before = await LoadLegAsync(conn, transaction, ownerUserId, tripId, tripLegId, ct);
            if (before is null) { await transaction.RollbackAsync(ct); return 0; }
            var shape = TripLegShape.Resolve(request);
            var affected = await ExecuteGuardedAsync(
                () => conn.ExecuteAsync(new CommandDefinition(LegSql("Update"), new
                {
                    TripLegId = tripLegId, TripId = tripId, OwnerUserId = ownerUserId,
                    request.Title, shape.Origin, shape.Destination,
                    request.StartLocal, request.StartTimeZoneId, request.EndLocal, request.EndTimeZoneId,
                    StartAt = ToInstant(request.StartLocal, request.StartTimeZoneId),
                    EndAt = ToInstant(request.EndLocal, request.EndTimeZoneId),
                    request.Notes,
                    shape.LegKind, shape.TransportationMode, shape.TravelCost, shape.ConfirmationCode,
                    SortOrder = 0
                }, transaction, cancellationToken: ct)),
                "This trip leg still has items, so it cannot become a flight, train, bus, or boat leg.");
            if (affected > 0 && LegChanged(before, request, shape))
            {
                await _updates.AppendAsync(conn, transaction, new(
                    tripId, "leg", "leg.updated", "leg", tripLegId,
                    TripUpdateWriter.SafeTitle(request.Title, before.Title),
                    "Updated a trip leg.", actor, (recordedAtUtc ?? DateTimeOffset.UtcNow).ToUniversalTime()), ct);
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

    public async Task<int> DeleteLegAsync(
        string ownerUserId,
        Guid tripId,
        Guid tripLegId,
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
            if (trip is null) { await transaction.RollbackAsync(ct); return 0; }
            var before = await LoadLegAsync(conn, transaction, ownerUserId, tripId, tripLegId, ct);
            if (before is null) { await transaction.RollbackAsync(ct); return 0; }
            var affected = await conn.ExecuteAsync(new CommandDefinition(LegSql("Delete"),
                new { TripLegId = tripLegId, TripId = tripId, OwnerUserId = ownerUserId },
                transaction, cancellationToken: ct));
            if (affected > 0)
            {
                await _updates.AppendAsync(conn, transaction, new(
                    tripId, "leg", "leg.deleted", "leg", tripLegId,
                    TripUpdateWriter.SafeTitle(before.Title, "Trip leg"),
                    "Removed a trip leg.", actor, (recordedAtUtc ?? DateTimeOffset.UtcNow).ToUniversalTime()), ct);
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

    public async Task<Guid?> CreateTrackedItemAsync(
        string ownerUserId,
        Guid tripId,
        CreateTrackedItemRequest request,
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
            if (trip is null) { await transaction.RollbackAsync(ct); return null; }
            var id = Guid.NewGuid();
            var rows = await ExecuteGuardedAsync(
                () => conn.ExecuteAsync(new CommandDefinition(ItemSql("Insert"), new
                {
                    TrackedItemId = id, TripId = tripId, TripLegId = request.TripLegId, OwnerUserId = ownerUserId,
                    request.ItemType, request.Title, request.Location,
                    request.StartLocal, request.StartTimeZoneId, request.EndLocal, request.EndTimeZoneId,
                    StartsAt = ToInstant(request.StartLocal, request.StartTimeZoneId),
                    EndsAt = request.EndLocal is { } endLocal
                        ? ToInstant(endLocal, request.EndTimeZoneId ?? request.StartTimeZoneId)
                        : (DateTimeOffset?)null,
                    DisplayColor = TrackedItemColors.Normalize(request.DisplayColor),
                    request.ConfirmationCode, request.Notes, request.EstimatedCost,
                    SortOrder = 0, NowUtc = nowUtc
                }, transaction, cancellationToken: ct)),
                ItemPlacementMessage);
            if (rows == 0) { await transaction.RollbackAsync(ct); return null; }
            await _updates.AppendAsync(conn, transaction, new(
                tripId, "item", "item.created", "item", id,
                TripUpdateWriter.SafeTitle(request.Title, "Trip item"),
                "Added a trip item.", actor, nowUtc.ToUniversalTime()), ct);
            await transaction.CommitAsync(ct);
            return id;
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    public async Task<int> UpdateTrackedItemAsync(
        string ownerUserId,
        Guid tripId,
        Guid trackedItemId,
        UpdateTrackedItemRequest request,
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
            if (trip is null) { await transaction.RollbackAsync(ct); return 0; }
            var before = await LoadTrackedItemAsync(conn, transaction, ownerUserId, tripId, trackedItemId, ct);
            if (before is null) { await transaction.RollbackAsync(ct); return 0; }
            var affected = await ExecuteGuardedAsync(
                () => conn.ExecuteAsync(new CommandDefinition(ItemSql("Update"), new
                {
                    TrackedItemId = trackedItemId, TripId = tripId, TripLegId = request.TripLegId, OwnerUserId = ownerUserId,
                    request.ItemType, request.Title, request.Location,
                    request.StartLocal, request.StartTimeZoneId, request.EndLocal, request.EndTimeZoneId,
                    StartsAt = ToInstant(request.StartLocal, request.StartTimeZoneId),
                    EndsAt = request.EndLocal is { } endLocal
                        ? ToInstant(endLocal, request.EndTimeZoneId ?? request.StartTimeZoneId)
                        : (DateTimeOffset?)null,
                    DisplayColor = TrackedItemColors.Normalize(request.DisplayColor),
                    request.ConfirmationCode, request.Notes, request.EstimatedCost,
                    SortOrder = 0
                }, transaction, cancellationToken: ct)),
                ItemPlacementMessage);
            if (affected > 0 && ItemChanged(before, request))
            {
                await _updates.AppendAsync(conn, transaction, new(
                    tripId, "item", "item.updated", "item", trackedItemId,
                    TripUpdateWriter.SafeTitle(request.Title, before.Title),
                    "Updated a trip item.", actor, (recordedAtUtc ?? DateTimeOffset.UtcNow).ToUniversalTime()), ct);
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

    public async Task<int> DeleteTrackedItemAsync(
        string ownerUserId,
        Guid tripId,
        Guid trackedItemId,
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
            if (trip is null) { await transaction.RollbackAsync(ct); return 0; }
            var before = await LoadTrackedItemAsync(conn, transaction, ownerUserId, tripId, trackedItemId, ct);
            if (before is null) { await transaction.RollbackAsync(ct); return 0; }
            var affected = await conn.ExecuteAsync(new CommandDefinition(ItemSql("Delete"),
                new { TrackedItemId = trackedItemId, TripId = tripId, OwnerUserId = ownerUserId },
                transaction, cancellationToken: ct));
            if (affected > 0)
            {
                await _updates.AppendAsync(conn, transaction, new(
                    tripId, "item", "item.deleted", "item", trackedItemId,
                    TripUpdateWriter.SafeTitle(before.Title, "Trip item"),
                    "Removed a trip item.", actor, (recordedAtUtc ?? DateTimeOffset.UtcNow).ToUniversalTime()), ct);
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

    public async Task<TripDraftConfirmationResult?> ConfirmTrackedItemFromDraftAsync(
        string ownerUserId,
        Guid tripId,
        Guid draftId,
        CreateTrackedItemRequest request,
        TripUpdateActorContext actor,
        DateTimeOffset nowUtc,
        CancellationToken ct)
    {
        await using var conn = await _factory.CreateOpenConnectionAsync(ct);
        await using var transaction = await conn.BeginTransactionAsync(ct);
        try
        {
            var trip = await _updates.LockTripForMutationAsync(conn, transaction, ownerUserId, tripId, actor, ct);
            if (trip is null) { await transaction.RollbackAsync(ct); return null; }
            var draft = await LockDraftForConfirmationAsync(conn, transaction, draftId, actor.ActorUserId, ct);
            if (draft is null || draft.TripId != tripId || draft.ProposedOutcome != DraftOutcomes.Item)
            {
                await transaction.RollbackAsync(ct);
                return null;
            }
            if (draft.ReviewStatus != "pending_review")
            {
                await transaction.CommitAsync(ct);
                return draft.ReviewStatus == "confirmed" && draft.TrackedItemId is { } existingItemId
                    ? new TripDraftConfirmationResult(tripId, existingItemId, AlreadyConfirmed: true)
                    : null;
            }
            if (draft.EstimatedCost is not null
               && !string.Equals(draft.EstimatedCostCurrencyCode, trip.CurrencyCode, StringComparison.Ordinal))
            {
               throw new TripDraftCurrencyMismatchException();
            }

            var itemId = Guid.NewGuid();
            var created = await ExecuteGuardedAsync(
                () => conn.ExecuteAsync(new CommandDefinition(ItemSql("Insert"), new
                {
                    TrackedItemId = itemId, TripId = tripId, TripLegId = request.TripLegId, OwnerUserId = ownerUserId,
                    request.ItemType, request.Title, request.Location,
                    request.StartLocal, request.StartTimeZoneId, request.EndLocal, request.EndTimeZoneId,
                    StartsAt = ToInstant(request.StartLocal, request.StartTimeZoneId),
                    EndsAt = request.EndLocal is { } endLocal
                        ? ToInstant(endLocal, request.EndTimeZoneId ?? request.StartTimeZoneId)
                        : (DateTimeOffset?)null,
                    DisplayColor = TrackedItemColors.Normalize(request.DisplayColor),
                    request.ConfirmationCode, request.Notes, request.EstimatedCost,
                    SortOrder = 0, NowUtc = nowUtc
                }, transaction, cancellationToken: ct)),
                ItemPlacementMessage);
            if (created == 0) { await transaction.RollbackAsync(ct); return null; }
            if (!await MarkDraftConfirmedAsync(conn, transaction, draftId, actor.ActorUserId, itemId, null, ct))
            {
                await transaction.RollbackAsync(ct);
                return null;
            }
            await _updates.AppendAsync(conn, transaction, new(
                tripId, "item", "item.created", "item", itemId,
                TripUpdateWriter.SafeTitle(request.Title, "Trip item"),
                "Added a trip item from Inbox Planner.", actor with { WorkflowSource = TripUpdateWorkflowSource.InboxPlanner },
                nowUtc.ToUniversalTime()), ct);
            await transaction.CommitAsync(ct);
            return new TripDraftConfirmationResult(tripId, itemId, AlreadyConfirmed: false);
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    public async Task<TripDraftConfirmationResult?> ConfirmLegFromDraftAsync(
        string ownerUserId,
        Guid tripId,
        Guid draftId,
        CreateTripLegRequest request,
        TripUpdateActorContext actor,
        DateTimeOffset nowUtc,
        CancellationToken ct)
    {
        await using var conn = await _factory.CreateOpenConnectionAsync(ct);
        await using var transaction = await conn.BeginTransactionAsync(ct);
        try
        {
            var trip = await _updates.LockTripForMutationAsync(conn, transaction, ownerUserId, tripId, actor, ct);
            if (trip is null) { await transaction.RollbackAsync(ct); return null; }
            var draft = await LockDraftForConfirmationAsync(conn, transaction, draftId, actor.ActorUserId, ct);
            if (draft is null || draft.TripId != tripId || draft.ProposedOutcome != DraftOutcomes.Leg)
            {
                await transaction.RollbackAsync(ct);
                return null;
            }
            if (draft.ReviewStatus != "pending_review")
            {
                await transaction.CommitAsync(ct);
                return draft.ReviewStatus == "confirmed" && draft.CreatedTripLegId is { } existingLegId
                    ? new TripDraftConfirmationResult(tripId, existingLegId, AlreadyConfirmed: true)
                    : null;
            }

            var legId = Guid.NewGuid();
            var shape = TripLegShape.Resolve(request);
            var created = await conn.ExecuteAsync(new CommandDefinition(LegSql("Insert"), new
            {
                TripLegId = legId, TripId = tripId, OwnerUserId = ownerUserId,
                request.Title, shape.Origin, shape.Destination,
                request.StartLocal, request.StartTimeZoneId, request.EndLocal, request.EndTimeZoneId,
                StartAt = ToInstant(request.StartLocal, request.StartTimeZoneId),
                EndAt = ToInstant(request.EndLocal, request.EndTimeZoneId),
                request.Notes,
                shape.LegKind, shape.TransportationMode, shape.TravelCost, shape.ConfirmationCode,
                SortOrder = 0, NowUtc = nowUtc
            }, transaction, cancellationToken: ct));
            if (created == 0) { await transaction.RollbackAsync(ct); return null; }
            if (!await MarkDraftConfirmedAsync(conn, transaction, draftId, actor.ActorUserId, null, legId, ct))
            {
                await transaction.RollbackAsync(ct);
                return null;
            }
            await _updates.AppendAsync(conn, transaction, new(
                tripId, "leg", "leg.created", "leg", legId,
                TripUpdateWriter.SafeTitle(request.Title, "Trip leg"),
                "Added a trip leg from Inbox Planner.", actor with { WorkflowSource = TripUpdateWorkflowSource.InboxPlanner },
                nowUtc.ToUniversalTime()), ct);
            await transaction.CommitAsync(ct);
            return new TripDraftConfirmationResult(tripId, legId, AlreadyConfirmed: false);
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    private async Task<LockedDraftRow?> LockDraftForConfirmationAsync(
        System.Data.Common.DbConnection connection,
        System.Data.Common.DbTransaction transaction,
        Guid draftId,
        string userId,
        CancellationToken ct)
    {
        var query = _sql.Get("Commands/EmailIngestion/LockParsedItemDraftForConfirmation.sql");
        return await connection.QuerySingleOrDefaultAsync<LockedDraftRow>(new CommandDefinition(
            query,
            new { ParsedItemDraftId = draftId, UserId = userId },
            transaction,
            cancellationToken: ct));
    }

    private async Task<bool> MarkDraftConfirmedAsync(
        System.Data.Common.DbConnection connection,
        System.Data.Common.DbTransaction transaction,
        Guid draftId,
        string userId,
        Guid? itemId,
        Guid? legId,
        CancellationToken ct)
    {
        var command = _sql.Get("Commands/EmailIngestion/UpdateParsedItemDraftReviewStatus.sql");
        var updated = await connection.QuerySingleOrDefaultAsync<Guid?>(new CommandDefinition(command, new
        {
            ParsedItemDraftId = draftId,
            UserId = userId,
            ReviewStatus = "confirmed",
            TrackedItemId = itemId,
            ProposedOutcome = itemId is null ? DraftOutcomes.Leg : DraftOutcomes.Item,
            CreatedTripLegId = legId
        }, transaction, cancellationToken: ct));
        return updated.HasValue;
    }

    private sealed record LockedDraftRow(
        Guid? TripId,
        string ProposedOutcome,
        string ReviewStatus,
        Guid? TrackedItemId,
        Guid? CreatedTripLegId,
        decimal? EstimatedCost,
        string? EstimatedCostCurrencyCode);

    public async Task<int> CountItemsForLegAsync(string ownerUserId, Guid tripId, Guid tripLegId, CancellationToken ct)
    {
        await using var conn = await _factory.CreateOpenConnectionAsync(ct);
        return await conn.ExecuteScalarAsync<int>(new CommandDefinition(ItemSql("CountByLeg"), new { OwnerUserId = ownerUserId, TripId = tripId, TripLegId = tripLegId }, cancellationToken: ct));
    }

    Task<Guid?> ITripItemRepository.CreateLegAsync(
        string ownerUserId, Guid tripId, CreateTripLegRequest request, DateTimeOffset nowUtc, CancellationToken ct)
        => CreateLegAsync(ownerUserId, tripId, request, nowUtc, ct, null);

    Task<int> ITripItemRepository.UpdateLegAsync(
        string ownerUserId, Guid tripId, Guid tripLegId, UpdateTripLegRequest request, CancellationToken ct)
        => UpdateLegAsync(ownerUserId, tripId, tripLegId, request, ct, null, null);

    Task<int> ITripItemRepository.DeleteLegAsync(string ownerUserId, Guid tripId, Guid tripLegId, CancellationToken ct)
        => DeleteLegAsync(ownerUserId, tripId, tripLegId, ct, null, null);

    Task<Guid?> ITripItemRepository.CreateTrackedItemAsync(
        string ownerUserId, Guid tripId, CreateTrackedItemRequest request, DateTimeOffset nowUtc, CancellationToken ct)
        => CreateTrackedItemAsync(ownerUserId, tripId, request, nowUtc, ct, null);

    Task<int> ITripItemRepository.UpdateTrackedItemAsync(
        string ownerUserId, Guid tripId, Guid trackedItemId, UpdateTrackedItemRequest request, CancellationToken ct)
        => UpdateTrackedItemAsync(ownerUserId, tripId, trackedItemId, request, ct, null, null);

    Task<int> ITripItemRepository.DeleteTrackedItemAsync(
        string ownerUserId, Guid tripId, Guid trackedItemId, CancellationToken ct)
        => DeleteTrackedItemAsync(ownerUserId, tripId, trackedItemId, ct, null, null);

    private async Task<TripLegDto?> LoadLegAsync(
        System.Data.Common.DbConnection connection,
        System.Data.Common.DbTransaction transaction,
        string ownerUserId,
        Guid tripId,
        Guid tripLegId,
        CancellationToken ct)
    {
        var rows = await connection.QueryAsync<TripLegDto>(new CommandDefinition(
            LegSql("SelectByTrip"),
            new { OwnerUserId = ownerUserId, TripId = tripId },
            transaction,
            cancellationToken: ct));
        return rows.FirstOrDefault(leg => leg.TripLegId == tripLegId);
    }

    private async Task<TrackedItemDto?> LoadTrackedItemAsync(
        System.Data.Common.DbConnection connection,
        System.Data.Common.DbTransaction transaction,
        string ownerUserId,
        Guid tripId,
        Guid trackedItemId,
        CancellationToken ct)
    {
        var rows = await connection.QueryAsync<TrackedItemDto>(new CommandDefinition(
            ItemSql("SelectByTrip"),
            new { OwnerUserId = ownerUserId, TripId = tripId },
            transaction,
            cancellationToken: ct));
        return rows.FirstOrDefault(item => item.TrackedItemId == trackedItemId);
    }

    private static bool LegChanged(TripLegDto before, UpdateTripLegRequest request, TripLegShape shape) =>
        before.Title != request.Title
        || before.Origin != shape.Origin
        || before.Destination != shape.Destination
        || before.StartLocal != request.StartLocal
        || before.StartTimeZoneId != request.StartTimeZoneId
        || before.EndLocal != request.EndLocal
        || before.EndTimeZoneId != request.EndTimeZoneId
        || before.Notes != request.Notes
        || before.LegKind != shape.LegKind
        || before.TransportationMode != shape.TransportationMode
        || before.TravelCost != shape.TravelCost
        || before.ConfirmationCode != shape.ConfirmationCode
        || before.SortOrder != 0;

    private static bool ItemChanged(TrackedItemDto before, UpdateTrackedItemRequest request) =>
        before.TripLegId != request.TripLegId
        || before.ItemType != request.ItemType
        || before.Title != request.Title
        || before.Location != request.Location
        || before.StartLocal != request.StartLocal
        || before.StartTimeZoneId != request.StartTimeZoneId
        || before.EndLocal != request.EndLocal
        || before.EndTimeZoneId != request.EndTimeZoneId
        || before.DisplayColor != TrackedItemColors.Normalize(request.DisplayColor)
        || before.ConfirmationCode != request.ConfirmationCode
        || before.Notes != request.Notes
        || before.EstimatedCost != request.EstimatedCost
        || before.SortOrder != 0;

    private static DateTimeOffset ToInstant(DateTime local, string timeZoneId)
    {
        var timeZone = TimezoneOptions.FindTimeZone(timeZoneId) ?? TimeZoneInfo.Utc;
        var unspecifiedLocal = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
        var offset = timeZone.GetUtcOffset(unspecifiedLocal);
        return new DateTimeOffset(unspecifiedLocal, offset).ToUniversalTime();
    }

    private static async Task<int> ExecuteGuardedAsync(Func<Task<int>> execute, string message)
    {
        try
        {
            return await execute();
        }
        catch (PostgresException ex) when (ex.ConstraintName == TripLegItemEligibilityException.ConstraintName)
        {
            throw new TripLegItemEligibilityException(message, ex);
        }
    }
}

internal static class SqlSections
{
    /// <summary>
    /// Extracts a named SQL section. Sections are delimited by lines starting with
    /// <c>-- @Name</c>. Returns text from the named marker to the next marker or EOF.
    /// </summary>
    public static string Extract(string source, string sectionName)
    {
        var marker = "-- @" + sectionName;
        var startIdx = source.IndexOf(marker, StringComparison.Ordinal);
        if (startIdx < 0) throw new InvalidOperationException($"SQL section '{sectionName}' not found.");
        startIdx = source.IndexOf('\n', startIdx) + 1;
        var nextIdx = source.IndexOf("\n-- @", startIdx, StringComparison.Ordinal);
        var body = nextIdx < 0 ? source[startIdx..] : source[startIdx..nextIdx];
        return body.Trim();
    }
}
