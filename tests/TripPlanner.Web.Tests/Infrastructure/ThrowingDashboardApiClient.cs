using TripPlanner.Contracts.Dashboard;
using TripPlanner.Web.Features.Dashboard;

namespace TripPlanner.Web.Tests.Infrastructure;

/// <summary>An <see cref="IDashboardApiClient"/> that records and rejects any call; visitor pages must never make one.</summary>
public sealed class ThrowingDashboardApiClient : IDashboardApiClient
{
    public bool WasCalled { get; private set; }

    public Task<DashboardSummaryResponse> GetSummaryAsync(int? limit = null, CancellationToken ct = default)
    {
        WasCalled = true;
        throw new InvalidOperationException("Visitor pages must not load dashboard data.");
    }
}
