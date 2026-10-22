using System.Data.Common;
using Dapper;
using TripPlanner.Contracts.TripUpdates;
using TripPlanner.Database.Sql;

namespace TripPlanner.Database.TripUpdates;

/// <summary>Connection/transaction-taking append path shared by feature mutation repositories.</summary>
internal sealed class TripUpdateWriter(ISqlFileProvider sql)
{
    public async Task<LockedTripSnapshot?> LockTripForMutationAsync(
        DbConnection connection,
        DbTransaction transaction,
        string ownerUserId,
        Guid tripId,
        TripUpdateActorContext actor,
        CancellationToken cancellationToken)
    {
        var trip = await connection.QuerySingleOrDefaultAsync<LockedTripSnapshot>(new CommandDefinition(
            sql.Get("Commands/TripUpdates/LockTripForMutation.sql"),
            new { TripId = tripId, OwnerUserId = ownerUserId },
            transaction,
            cancellationToken: cancellationToken));
        if (trip is null) return null;

        var canWrite = await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
            sql.Get("Queries/TripUpdates/CanWriteTripUpdates.sql"),
            new
            {
                TripId = tripId,
                OwnerUserId = ownerUserId,
                CallerUserId = actor.ActorUserId,
                CallerEmail = actor.CallerEmail
            },
            transaction,
            cancellationToken: cancellationToken));
        return canWrite ? trip : null;
    }

    public async Task<TripUpdateResponse> AppendAsync(
        DbConnection connection,
        DbTransaction transaction,
        TripUpdateAppend update,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentNullException.ThrowIfNull(transaction);
        ArgumentNullException.ThrowIfNull(update);

        var command = sql.Get("Commands/TripUpdates/AppendTripUpdate.sql");
        return await connection.QuerySingleAsync<TripUpdateResponse>(new CommandDefinition(command, new
        {
            TripUpdateId = Guid.NewGuid(),
            update.TripId,
            update.Category,
            update.Operation,
            update.SubjectType,
            update.SubjectId,
            update.SubjectTitle,
            update.Message,
            ActorUserId = update.Actor.ActorUserId,
            ActorDisplayName = BoundName(
                update.Actor.ActorDisplayName,
                update.Actor.ActorUserId,
                update.Actor.CallerEmail),
            WorkflowSource = ToDbString(update.Actor.WorkflowSource),
            update.RecordedAtUtc,
            update.ClientRequestId
        }, transaction, cancellationToken: cancellationToken));
    }

    internal static string ToDbString(TripUpdateWorkflowSource source) => source switch
    {
        TripUpdateWorkflowSource.Application => "application",
        TripUpdateWorkflowSource.InboxPlanner => "inbox-planner",
        _ => throw new ArgumentOutOfRangeException(nameof(source), source, "Unknown trip update workflow source.")
    };

    private static string? BoundName(string? name, string actorUserId, string? callerEmail)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;
        var trimmed = name.Trim();
        if (string.Equals(trimmed, actorUserId, StringComparison.OrdinalIgnoreCase)
            || (!string.IsNullOrWhiteSpace(callerEmail)
                && string.Equals(trimmed, callerEmail.Trim(), StringComparison.OrdinalIgnoreCase))
            || trimmed.Contains('@', StringComparison.Ordinal)
            || Guid.TryParse(trimmed, out _))
        {
            return null;
        }
        return trimmed.Length <= TripUpdateLimits.MaximumActorDisplayNameLength
            ? trimmed
            : trimmed[..TripUpdateLimits.MaximumActorDisplayNameLength];
    }

    internal static string SafeTitle(string? title, string fallback)
    {
        var safe = string.IsNullOrWhiteSpace(title) ? fallback : title.Trim();
        return safe.Length <= TripUpdateLimits.MaximumSubjectTitleLength
            ? safe
            : safe[..TripUpdateLimits.MaximumSubjectTitleLength];
    }

    internal sealed record LockedTripSnapshot(
        string Name,
        string? Description,
        DateOnly StartDate,
        DateOnly EndDate,
        string CurrencyCode);
}
