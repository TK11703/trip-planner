namespace TripPlanner.Web.Features.Feedback;

public enum FeedbackKind { Success, Info, Warning, Error }

public sealed record FeedbackAction(string Label, Func<Task> Invoke);

public sealed record FeedbackNotice(
    Guid Id, FeedbackKind Kind, string Message, FeedbackAction? Action, DateTimeOffset RaisedAt);

/// <summary>Transient, per-circuit notices shown by <c>FeedbackHost</c>; holds no persistent state.</summary>
public interface IFeedbackService
{
    event Action? Changed;

    IReadOnlyList<FeedbackNotice> Notices { get; }

    Guid Show(FeedbackKind kind, string message, FeedbackAction? action = null);

    void Dismiss(Guid id);
}
