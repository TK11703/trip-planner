using System.Text.Json;
using TripPlanner.Contracts.TripUpdates;
using TripPlanner.Database.TripUpdates;

namespace TripPlanner.Api.Features.TripUpdates;

public enum TripUpdateServiceStatus
{
    Success,
    InvalidCursor,
    NotFoundOrDenied,
    Conflict
}

public sealed record TripUpdateServiceResult(
    TripUpdateServiceStatus Status,
    TripUpdatePageResponse? Page = null,
    TripUpdateResponse? Entry = null,
    bool IsCreated = false);

public sealed class TripUpdateService(ITripUpdateRepository repository)
{
    public async Task<TripUpdateServiceResult> GetPageAsync(
        string ownerUserId,
        Guid tripId,
        string callerUserId,
        string? callerEmail,
        int pageSize,
        string? before,
        CancellationToken cancellationToken)
    {
        if (pageSize is < 1 or > TripUpdateLimits.MaximumPageSize)
        {
            return new TripUpdateServiceResult(TripUpdateServiceStatus.InvalidCursor);
        }

        TripUpdateCursor? cursor = null;
        if (before is not null)
        {
            if (before.Length is 0 or > TripUpdateLimits.MaximumCursorLength
                || !TryDecodeCursor(before, tripId, out cursor))
            {
                return new TripUpdateServiceResult(TripUpdateServiceStatus.InvalidCursor);
            }
        }

        var page = await repository.GetPageAsync(
            ownerUserId,
            tripId,
            callerUserId,
            callerEmail,
            pageSize,
            cursor,
            cancellationToken);
        if (!page.IsAuthorized)
        {
            return new TripUpdateServiceResult(TripUpdateServiceStatus.NotFoundOrDenied);
        }

        var next = page.HasMore && page.Items.Count > 0
            ? EncodeCursor(new TripUpdateCursor(tripId, page.Items[^1].RecordedAtUtc, page.Items[^1].TripUpdateId))
            : null;
        return new TripUpdateServiceResult(
            TripUpdateServiceStatus.Success,
            new TripUpdatePageResponse(page.Items, next));
    }

    public async Task<TripUpdateServiceResult> AddNoteAsync(
        string ownerUserId,
        Guid tripId,
        TripUpdateActorContext actor,
        CreateTripNoteRequest request,
        DateTimeOffset recordedAtUtc,
        CancellationToken cancellationToken)
    {
        var message = TripUpdateText.NormalizePlainText(request.Message);
        var result = await repository.AddNoteAsync(
            ownerUserId,
            tripId,
            actor,
            request.ClientRequestId,
            message,
            recordedAtUtc,
            cancellationToken);
        return result.Status switch
        {
            TripUpdateNoteStatus.Created => new TripUpdateServiceResult(TripUpdateServiceStatus.Success, Entry: result.Entry, IsCreated: true),
            TripUpdateNoteStatus.Existing => new TripUpdateServiceResult(TripUpdateServiceStatus.Success, Entry: result.Entry),
            TripUpdateNoteStatus.Conflict => new TripUpdateServiceResult(TripUpdateServiceStatus.Conflict),
            _ => new TripUpdateServiceResult(TripUpdateServiceStatus.NotFoundOrDenied)
        };
    }

    private static string EncodeCursor(TripUpdateCursor cursor)
    {
        var json = JsonSerializer.SerializeToUtf8Bytes(new CursorPayload(
            cursor.TripId,
            cursor.RecordedAtUtc.ToUniversalTime(),
            cursor.TripUpdateId));
        return Convert.ToBase64String(json).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    private static bool TryDecodeCursor(string value, Guid tripId, out TripUpdateCursor? cursor)
    {
        cursor = null;
        try
        {
            var base64 = value.Replace('-', '+').Replace('_', '/');
            base64 = base64.PadRight((base64.Length + 3) / 4 * 4, '=');
            var payload = JsonSerializer.Deserialize<CursorPayload>(Convert.FromBase64String(base64));
            if (payload is null || payload.Version != 1 || payload.TripId != tripId
                || payload.TripUpdateId == Guid.Empty || payload.RecordedAtUtc.Offset != TimeSpan.Zero)
            {
                return false;
            }
            cursor = new TripUpdateCursor(payload.TripId, payload.RecordedAtUtc, payload.TripUpdateId);
            return true;
        }
        catch (Exception ex) when (ex is FormatException or JsonException or ArgumentException)
        {
            return false;
        }
    }

    private sealed record CursorPayload(Guid TripId, DateTimeOffset RecordedAtUtc, Guid TripUpdateId, int Version = 1);
}
