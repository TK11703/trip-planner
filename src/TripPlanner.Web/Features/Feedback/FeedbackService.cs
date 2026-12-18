namespace TripPlanner.Web.Features.Feedback;

public sealed class FeedbackService : IFeedbackService
{
    public const int MaxVisible = 3;

    private readonly object _gate = new();
    private List<FeedbackNotice> _notices = [];

    public event Action? Changed;

    public IReadOnlyList<FeedbackNotice> Notices
    {
        get
        {
            lock (_gate)
            {
                return _notices;
            }
        }
    }

    public Guid Show(FeedbackKind kind, string message, FeedbackAction? action = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
        var notice = new FeedbackNotice(Guid.NewGuid(), kind, message.Trim(), action, DateTimeOffset.UtcNow);

        lock (_gate)
        {
            var next = new List<FeedbackNotice>(_notices) { notice };
            // Quiet notices go first so a warning or error is never pushed out by routine confirmations.
            while (next.Count > MaxVisible)
            {
                var drop = next.FindIndex(n => n.Kind is FeedbackKind.Success or FeedbackKind.Info);
                if (drop < 0) drop = 0;
                next.RemoveAt(drop);
            }

            _notices = next;
        }

        Changed?.Invoke();
        return notice.Id;
    }

    public void Dismiss(Guid id)
    {
        lock (_gate)
        {
            if (_notices.All(n => n.Id != id)) return;
            _notices = _notices.Where(n => n.Id != id).ToList();
        }

        Changed?.Invoke();
    }
}
