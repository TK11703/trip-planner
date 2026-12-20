using System.Diagnostics;
using System.Net.Http.Json;
using TripPlanner.Api.Tests.Infrastructure;
using TripPlanner.Contracts.Dashboard;
using Xunit;
using Xunit.Abstractions;
using static TripPlanner.Api.Tests.Dashboard.DashboardTestSupport;

namespace TripPlanner.Api.Tests.Dashboard;

/// <summary>SC-005: the summary answers within 500 ms at p95 for 200 trips and 5,000 items (approved decision 2: asserted
/// on the Testcontainers database; the measured value is recorded in quickstart.md section 10).</summary>
[Trait("Category", "Performance")]
[Collection(PostgresApiFactory.ApiPostgresCollectionName)]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "xUnit disposes the seed through IAsyncLifetime.")]
public sealed class DashboardPerformanceTests : IAsyncLifetime
{
    private const int Requests = 30;
    private static readonly TimeSpan Budget = TimeSpan.FromMilliseconds(500);

    private readonly PostgresApiFactory _factory;
    private readonly DashboardApiSeed _seed;
    private readonly ITestOutputHelper _output;

    public DashboardPerformanceTests(PostgresApiFactory factory, ITestOutputHelper output)
    {
        _factory = factory;
        _seed = new DashboardApiSeed(factory);
        _output = output;
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync() => await _seed.DisposeAsync();

    [Fact]
    public async Task TheSummary_IsWithinBudgetAtP95_AndStaysBounded_For200TripsAnd5000Items()
    {
        var user = NewUser("perf");
        var email = NewEmail();
        await _seed.SeedLargeAccountAsync(user, email, ownedTrips: 120, sharedTrips: 80, itemsPerTrip: 25, noiseShares: 300);
        using var client = CreateClient(_factory, user, email, DateTimeOffset.Parse("2027-06-10T12:00:00Z", System.Globalization.CultureInfo.InvariantCulture));

        for (var i = 0; i < 5; i++)
        {
            (await client.GetAsync("/api/dashboard/summary")).EnsureSuccessStatusCode();
        }

        var timings = new List<TimeSpan>();
        DashboardSummaryResponse? last = null;
        for (var i = 0; i < Requests; i++)
        {
            var stopwatch = Stopwatch.StartNew();
            using var response = await client.GetAsync("/api/dashboard/summary");
            last = await response.Content.ReadFromJsonAsync<DashboardSummaryResponse>();
            stopwatch.Stop();
            response.EnsureSuccessStatusCode();
            timings.Add(stopwatch.Elapsed);
        }

        var sorted = timings.OrderBy(t => t).ToArray();
        var p95 = sorted[(int)Math.Ceiling(Requests * 0.95) - 1];
        var message = $"Dashboard summary, 200 trips and 5,000 items, {Requests} requests: " +
                      $"min {sorted[0].TotalMilliseconds:F1} ms, median {sorted[Requests / 2].TotalMilliseconds:F1} ms, " +
                      $"p95 {p95.TotalMilliseconds:F1} ms, max {sorted[^1].TotalMilliseconds:F1} ms (budget {Budget.TotalMilliseconds:F0} ms).";
        _output.WriteLine(message);
        await File.WriteAllTextAsync(Path.Combine(AppContext.BaseDirectory, "dashboard-p95.txt"), message);

        Assert.True(p95 <= Budget, message);
        Assert.NotNull(last);
        Assert.Equal(200, last!.TotalTripCount);
        Assert.NotNull(last.NowTrip);
        Assert.True(last.NowTrip!.NextUp.Count <= 3);
        Assert.True(last.OtherTrips.Count <= 6);
    }
}
