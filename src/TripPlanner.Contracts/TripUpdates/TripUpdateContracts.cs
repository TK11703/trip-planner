namespace TripPlanner.Contracts.TripUpdates;

public enum TripUpdateCategory
{
    Audit,
    Leg,
    Item,
    Share,
    Note
}

public enum TripUpdateOperation
{
    NoteAdded,
    TripCreated,
    TripUpdated,
    LegCreated,
    LegUpdated,
    LegDeleted,
    ItemCreated,
    ItemUpdated,
    ItemDeleted,
    ShareAdded,
    ShareUpdated,
    ShareRemoved
}

public enum TripUpdateSubjectType
{
    Trip,
    Leg,
    Item
}

public enum TripUpdateWorkflowSource
{
    Application,
    InboxPlanner
}

/// <summary>A safe, display-ready trip activity entry. Database and actor identifiers are omitted.</summary>
public sealed record TripUpdateResponse(
    Guid TripUpdateId,
    Guid TripId,
    string Category,
    string Operation,
    string SubjectType,
    Guid SubjectId,
    string SubjectTitle,
    bool SubjectAvailable,
    string Message,
    string? ActorDisplayName,
    string WorkflowSource,
    DateTimeOffset RecordedAtUtc);

/// <summary>A bounded page of newest-first trip activity.</summary>
public sealed record TripUpdatePageResponse(
    IReadOnlyList<TripUpdateResponse> Items,
    string? NextCursor = null);

/// <summary>Request to append a general trip Note. All attribution is established by the server.</summary>
public sealed record CreateTripNoteRequest(Guid ClientRequestId, string? Message);

public static class TripUpdateLimits
{
    public const int DefaultPageSize = 50;
    public const int MaximumPageSize = 100;
    public const int MaximumCursorLength = 512;
    public const int MaximumMessageLength = 500;
    public const int MaximumSubjectTitleLength = 200;
    public const int MaximumActorDisplayNameLength = 200;
}

public static class TripUpdateText
{
    public static string SanitizePlainText(string? value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;

        var normalized = value.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        var builder = new System.Text.StringBuilder(normalized.Length);
        foreach (var character in normalized)
        {
            if (!char.IsControl(character) || character is '\n' or '\t')
            {
                builder.Append(character);
            }
        }

        return builder.ToString();
    }

    public static string NormalizePlainText(string? value) => SanitizePlainText(value).Trim();
}
