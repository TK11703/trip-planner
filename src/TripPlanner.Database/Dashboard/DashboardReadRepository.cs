using Dapper;
using TripPlanner.Database.Connections;
using TripPlanner.Database.Sql;

namespace TripPlanner.Database.Dashboard;

public sealed class DashboardReadRepository : IDashboardReadRepository
{
    private readonly IPostgresConnectionFactory _factory;
    private readonly ISqlFileProvider _sql;

    public DashboardReadRepository(IPostgresConnectionFactory factory, ISqlFileProvider sql)
    {
        _factory = factory;
        _sql = sql;
    }

    public async Task<DashboardFacts> GetFactsAsync(string userId, string? callerEmail, DateTimeOffset nowUtc, CancellationToken cancellationToken)
    {
        await using var conn = await _factory.CreateOpenConnectionAsync(cancellationToken);
        var query = _sql.Get("Queries/Dashboard/GetDashboardFacts.sql");
        await using var grid = await conn.QueryMultipleAsync(new CommandDefinition(
            query,
            new { UserId = userId, CallerEmail = callerEmail, NowUtc = nowUtc.ToUniversalTime() },
            cancellationToken: cancellationToken));

        var trips = (await grid.ReadAsync<DashboardTripFact>()).ToArray();
        var pendingDrafts = await grid.ReadSingleAsync<int>();
        var profileZone = await grid.ReadSingleOrDefaultAsync<string>();

        return new DashboardFacts(trips, pendingDrafts, profileZone);
    }

    public async Task<IReadOnlyList<DashboardNextUpRow>> GetNextUpAsync(
        string userId, string? callerEmail, Guid tripId, DateTimeOffset nowUtc, int take, CancellationToken cancellationToken)
    {
        await using var conn = await _factory.CreateOpenConnectionAsync(cancellationToken);
        var query = _sql.Get("Queries/Dashboard/GetDashboardNextUp.sql");
        var rows = await conn.QueryAsync<DashboardNextUpRow>(new CommandDefinition(
            query,
            new { UserId = userId, CallerEmail = callerEmail, TripId = tripId, NowUtc = nowUtc.ToUniversalTime(), Take = take },
            cancellationToken: cancellationToken));

        return rows.ToArray();
    }
}
