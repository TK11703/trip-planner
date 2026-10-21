using Dapper;
using TripPlanner.Contracts.TripUpdates;
using TripPlanner.Database.Connections;
using TripPlanner.Database.Sql;

namespace TripPlanner.Database.TripUpdates;

public sealed class TripUpdateRepository : ITripUpdateRepository
{
    private readonly IPostgresConnectionFactory _factory;
    private readonly ISqlFileProvider _sql;
    private readonly TripUpdateWriter _writer;

    public TripUpdateRepository(IPostgresConnectionFactory factory, ISqlFileProvider sql)
    {
        _factory = factory;
        _sql = sql;
        _writer = new TripUpdateWriter(sql);
    }

    public async Task<TripUpdatePageResult> GetPageAsync(
        string ownerUserId,
        Guid tripId,
        string callerUserId,
        string? callerEmail,
        int pageSize,
        TripUpdateCursor? before,
        CancellationToken cancellationToken)
    {
        if (pageSize is < 1 or > TripUpdateLimits.MaximumPageSize)
        {
            throw new ArgumentOutOfRangeException(nameof(pageSize));
        }
        if (before is not null && before.TripId != tripId)
        {
            throw new ArgumentException("Cursor belongs to another trip.", nameof(before));
        }

        await using var connection = await _factory.CreateOpenConnectionAsync(cancellationToken);
        var query = _sql.Get("Queries/TripUpdates/GetTripUpdates.sql");
        var rows = (await connection.QueryAsync<PageRow>(new CommandDefinition(query, new
        {
            OwnerUserId = ownerUserId,
            TripId = tripId,
            CallerUserId = callerUserId,
            CallerEmail = callerEmail,
            PageSize = pageSize + 1,
            BeforeAt = before?.RecordedAtUtc,
            BeforeId = before?.TripUpdateId
        }, cancellationToken: cancellationToken))).ToArray();

        var isAuthorized = rows.Length > 0 && rows[0].IsAuthorized;
        var entries = rows
            .Where(row => row.TripUpdateId.HasValue)
            .Take(pageSize + 1)
            .Select(Map)
            .ToArray();
        var hasMore = entries.Length > pageSize;
        return new TripUpdatePageResult(isAuthorized, entries.Take(pageSize).ToArray(), hasMore);
    }

    public async Task<TripUpdateNoteResult> AddNoteAsync(
        string ownerUserId,
        Guid tripId,
        TripUpdateActorContext actor,
        Guid clientRequestId,
        string normalizedMessage,
        DateTimeOffset recordedAtUtc,
        CancellationToken cancellationToken)
    {
        normalizedMessage = TripUpdateText.NormalizePlainText(normalizedMessage);
        ArgumentException.ThrowIfNullOrWhiteSpace(ownerUserId);
        ArgumentException.ThrowIfNullOrWhiteSpace(actor.ActorUserId);
        ArgumentException.ThrowIfNullOrWhiteSpace(normalizedMessage);
        if (clientRequestId == Guid.Empty) throw new ArgumentException("A request id is required.", nameof(clientRequestId));
        if (normalizedMessage.Length > TripUpdateLimits.MaximumMessageLength)
            throw new ArgumentOutOfRangeException(nameof(normalizedMessage));

        await using var connection = await _factory.CreateOpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            var trip = await connection.QuerySingleOrDefaultAsync<TripRow>(new CommandDefinition(
                _sql.Get("Commands/TripUpdates/LockTripForUpdate.sql"),
                new { TripId = tripId, OwnerUserId = ownerUserId },
                transaction,
                cancellationToken: cancellationToken));
            if (trip is null)
            {
                await transaction.RollbackAsync(cancellationToken);
                return new TripUpdateNoteResult(TripUpdateNoteStatus.NotFoundOrDenied, null);
            }

            var canWrite = await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
                _sql.Get("Queries/TripUpdates/CanWriteTripUpdates.sql"),
                new
                {
                    TripId = tripId,
                    OwnerUserId = ownerUserId,
                    CallerUserId = actor.ActorUserId,
                    CallerEmail = actor.CallerEmail
                },
                transaction,
                cancellationToken: cancellationToken));
            if (!canWrite)
            {
                await transaction.RollbackAsync(cancellationToken);
                return new TripUpdateNoteResult(TripUpdateNoteStatus.NotFoundOrDenied, null);
            }

            var previous = await connection.QuerySingleOrDefaultAsync<TripUpdateResponse>(new CommandDefinition(
                _sql.Get("Queries/TripUpdates/GetTripNoteByRequest.sql"),
                new { TripId = tripId, ActorUserId = actor.ActorUserId, ClientRequestId = clientRequestId },
                transaction,
                cancellationToken: cancellationToken));
            if (previous is not null)
            {
                await transaction.RollbackAsync(cancellationToken);
                var sameMessage = string.Equals(previous.Message, normalizedMessage, StringComparison.Ordinal);
                return new TripUpdateNoteResult(
                    sameMessage ? TripUpdateNoteStatus.Existing : TripUpdateNoteStatus.Conflict,
                    sameMessage ? previous : null);
            }

            var entry = await _writer.AppendAsync(
                connection,
                transaction,
                new TripUpdateAppend(
                    tripId,
                    "note",
                    "note.added",
                    "trip",
                    tripId,
                    trip.Name,
                    normalizedMessage,
                    actor with { WorkflowSource = TripUpdateWorkflowSource.Application },
                    recordedAtUtc.ToUniversalTime(),
                    clientRequestId),
                cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new TripUpdateNoteResult(TripUpdateNoteStatus.Created, entry);
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    private static TripUpdateResponse Map(PageRow row) => new(
        row.TripUpdateId!.Value,
        row.TripId,
        row.Category!,
        row.Operation!,
        row.SubjectType!,
        row.SubjectId!.Value,
        row.SubjectTitle!,
        row.SubjectAvailable,
        row.Message!,
        row.ActorDisplayName,
        row.WorkflowSource!,
        row.RecordedAtUtc!.Value);

    private sealed record TripRow(string Name);

    private sealed record PageRow(
        bool IsAuthorized,
        Guid? TripUpdateId,
        Guid TripId,
        string? Category,
        string? Operation,
        string? SubjectType,
        Guid? SubjectId,
        string? SubjectTitle,
        bool SubjectAvailable,
        string? Message,
        string? ActorDisplayName,
        string? WorkflowSource,
        DateTimeOffset? RecordedAtUtc);
}
