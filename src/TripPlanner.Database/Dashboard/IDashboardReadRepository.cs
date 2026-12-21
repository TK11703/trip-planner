namespace TripPlanner.Database.Dashboard;

public interface IDashboardReadRepository
{
    /// <summary>One command, three result sets: accessible trips with their facts, the caller's pending draft count,
    /// and the caller's profile time zone. <paramref name="userId"/> and <paramref name="callerEmail"/> must come from
    /// the validated claims.</summary>
    Task<DashboardFacts> GetFactsAsync(string userId, string? callerEmail, DateTimeOffset nowUtc, CancellationToken cancellationToken);

    /// <summary>The next unfinished tracked items and travel legs of one trip. The caller's access is re-checked in
    /// SQL: a trip the caller cannot open returns no rows.</summary>
    Task<IReadOnlyList<DashboardNextUpRow>> GetNextUpAsync(
        string userId, string? callerEmail, Guid tripId, DateTimeOffset nowUtc, int take, CancellationToken cancellationToken);
}
