using TripPlanner.Contracts.Dashboard;
using TripPlanner.Contracts.Trips;
using TripPlanner.Web.Features.Dashboard;

namespace TripPlanner.Web.Tests.Infrastructure;

/// <summary>A configurable <see cref="IDashboardApiClient"/>: returns a response, throws, or blocks until released.
/// Queued outcomes are used first (one per call); the default outcome serves every call after that.</summary>
public sealed class StubDashboardApiClient : IDashboardApiClient
{
    private readonly Queue<Func<CancellationToken, Task<DashboardSummaryResponse>>> _outcomes = new();
    private Func<CancellationToken, Task<DashboardSummaryResponse>> _default;

    public StubDashboardApiClient(DashboardSummaryResponse? response = null)
    {
        var value = response ?? Empty();
        _default = _ => Task.FromResult(value);
    }

    public int Calls { get; private set; }
    public List<int?> Limits { get; } = [];
    public List<CancellationToken> Tokens { get; } = [];

    public StubDashboardApiClient Returns(DashboardSummaryResponse response)
    {
        _default = _ => Task.FromResult(response);
        return this;
    }

    public StubDashboardApiClient Throws(Exception exception)
    {
        _default = _ => Task.FromException<DashboardSummaryResponse>(exception);
        return this;
    }

    public StubDashboardApiClient ThenReturns(DashboardSummaryResponse response)
    {
        _outcomes.Enqueue(_ => Task.FromResult(response));
        return this;
    }

    public StubDashboardApiClient ThenThrows(Exception exception)
    {
        _outcomes.Enqueue(_ => Task.FromException<DashboardSummaryResponse>(exception));
        return this;
    }

    /// <summary>The next call waits until the returned source is completed. A cancelled token cancels the wait.</summary>
    public TaskCompletionSource<DashboardSummaryResponse> ThenBlocks()
    {
        var gate = new TaskCompletionSource<DashboardSummaryResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        _outcomes.Enqueue(ct =>
        {
            ct.Register(() => gate.TrySetCanceled(ct));
            return gate.Task;
        });
        return gate;
    }

    public Task<DashboardSummaryResponse> GetSummaryAsync(int? limit = null, CancellationToken ct = default)
    {
        Calls++;
        Limits.Add(limit);
        Tokens.Add(ct);
        var outcome = _outcomes.Count > 0 ? _outcomes.Dequeue() : _default;
        return outcome(ct);
    }

    public static DashboardSummaryResponse Empty() => new(
        new DateTimeOffset(2027, 6, 10, 12, 0, 0, TimeSpan.Zero),
        NowTrip: null,
        new DashboardAttention(0, 0, 0, null, null),
        Array.Empty<TripSummary>(),
        TotalTripCount: 0);
}
