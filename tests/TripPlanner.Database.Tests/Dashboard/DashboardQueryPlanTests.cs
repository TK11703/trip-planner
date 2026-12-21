using Dapper;
using Npgsql;
using TripPlanner.Database.Sql;
using TripPlanner.Database.Tests.Infrastructure;
using Xunit;
using Xunit.Abstractions;

namespace TripPlanner.Database.Tests.Dashboard;

/// <summary>Records <c>EXPLAIN (ANALYZE, BUFFERS)</c> for both dashboard queries on the SC-005 data set (200 accessible
/// trips, 5,000 items, a few hundred shares). The plans are written to the test output and to
/// <c>dashboard-plans.txt</c> next to the test assembly; nothing asserts node types. They feed the index decision
/// in research D5 and quickstart section 10.</summary>
[Trait("Category", "Performance")]
[Collection(SharedPostgres.Name)]
public sealed class DashboardQueryPlanTests
{
    private static readonly DateTimeOffset Now = new(2027, 6, 10, 12, 0, 0, TimeSpan.Zero);

    private readonly PostgresFixture _fixture;
    private readonly ITestOutputHelper _output;

    public DashboardQueryPlanTests(PostgresFixture fixture, ITestOutputHelper output)
    {
        _fixture = fixture;
        _output = output;
    }

    [Fact]
    public async Task RecordsThePlansOfBothQueries_OnTheScenario5DataSet()
    {
        var user = $"plan-{Guid.NewGuid():N}";
        var email = $"{user}@example.test";
        var seed = new DashboardSeed(_fixture.ConnectionString);
        await using var _ = seed;
        await seed.SeedLargeAccountAsync(user, email, ownedTrips: 120, sharedTrips: 80, itemsPerTrip: 25, noiseShares: 300);

        await using var conn = new NpgsqlConnection(_fixture.ConnectionString);
        await conn.OpenAsync();
        await conn.ExecuteAsync("ANALYZE trips; ANALYZE trip_legs; ANALYZE tracked_items; ANALYZE trip_shares;");

        var sql = new SqlFileProvider();
        var facts = sql.Get("Queries/Dashboard/GetDashboardFacts.sql");
        var firstStatement = facts[..facts.IndexOf("SELECT COUNT(*)::int AS \"PendingDraftCount\"", StringComparison.Ordinal)].Trim().TrimEnd(';');
        var nextUp = sql.Get("Queries/Dashboard/GetDashboardNextUp.sql").Trim().TrimEnd(';');

        var tripId = await conn.ExecuteScalarAsync<Guid>(
            "SELECT trip_id FROM trips WHERE owner_user_id = @user AND start_date >= DATE '2027-06-11' ORDER BY start_date LIMIT 1", new { user });

        var factsPlan = await ExplainAsync(conn, firstStatement,
            new { UserId = user, CallerEmail = (string?)email, NowUtc = Now.UtcDateTime });
        var nextUpPlan = await ExplainAsync(conn, nextUp,
            new { UserId = user, CallerEmail = (string?)email, TripId = tripId, NowUtc = Now.UtcDateTime, Take = 3 });

        var report = $"=== GetDashboardFacts.sql (first statement) ===\n{factsPlan}\n\n=== GetDashboardNextUp.sql ===\n{nextUpPlan}\n";
        _output.WriteLine(report);
        await File.WriteAllTextAsync(Path.Combine(AppContext.BaseDirectory, "dashboard-plans.txt"), report);

        Assert.Contains("Execution Time", factsPlan);
        Assert.Contains("Execution Time", nextUpPlan);
    }

    private static async Task<string> ExplainAsync(NpgsqlConnection conn, string statement, object parameters)
    {
        var lines = await conn.QueryAsync<string>($"EXPLAIN (ANALYZE, BUFFERS) {statement}", parameters);
        return string.Join('\n', lines);
    }
}
