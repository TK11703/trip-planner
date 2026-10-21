using TripPlanner.Contracts.TripUpdates;

namespace TripPlanner.Database.TripUpdates;

/// <summary>Verified server-side attribution for an update; never a request DTO.</summary>
public sealed record TripUpdateActorContext(
    string ActorUserId,
    string? CallerEmail,
    string? ActorDisplayName,
    TripUpdateWorkflowSource WorkflowSource = TripUpdateWorkflowSource.Application);

/// <summary>Cursor tuple decoded and validated by the API service.</summary>
public sealed record TripUpdateCursor(Guid TripId, DateTimeOffset RecordedAtUtc, Guid TripUpdateId);

public sealed record TripUpdatePageResult(
    bool IsAuthorized,
    IReadOnlyList<TripUpdateResponse> Items,
    bool HasMore);

public enum TripUpdateNoteStatus
{
    Created,
    Existing,
    Conflict,
    NotFoundOrDenied
}

public sealed record TripUpdateNoteResult(TripUpdateNoteStatus Status, TripUpdateResponse? Entry);

/// <summary>Safe internal append values for mutation repositories.</summary>
public sealed record TripUpdateAppend(
    Guid TripId,
    string Category,
    string Operation,
    string SubjectType,
    Guid SubjectId,
    string SubjectTitle,
    string Message,
    TripUpdateActorContext Actor,
    DateTimeOffset RecordedAtUtc,
    Guid? ClientRequestId = null);

public interface ITripUpdateRepository
{
    Task<TripUpdatePageResult> GetPageAsync(
        string ownerUserId,
        Guid tripId,
        string callerUserId,
        string? callerEmail,
        int pageSize,
        TripUpdateCursor? before,
        CancellationToken cancellationToken);

    Task<TripUpdateNoteResult> AddNoteAsync(
        string ownerUserId,
        Guid tripId,
        TripUpdateActorContext actor,
        Guid clientRequestId,
        string normalizedMessage,
        DateTimeOffset recordedAtUtc,
        CancellationToken cancellationToken);
}
