using TripPlanner.Database.Dashboard;
using TripPlanner.Database.Sql;
using TripPlanner.Database.Tests.Infrastructure;
using Xunit;

namespace TripPlanner.Database.Tests.Dashboard;

/// <summary>SC-004 and FR-034: the number of database commands of a summary does not depend on how many trips,
/// items or drafts the account holds.</summary>
[Trait("Category", "DatabaseIntegration")]
[Collection(SharedPostgres.Name)]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "xUnit disposes the seed through IAsyncLifetime.")]
public sealed class DashboardRoundTripTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2027, 6, 10, 12, 0, 0, TimeSpan.Zero);

    private readonly PostgresFixture _fixture;
    private readonly DashboardSeed _seed;

    public DashboardRoundTripTests(PostgresFixture fixture)
    {
        _fixture = fixture;
        _seed = new DashboardSeed(fixture.ConnectionString);
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync() => await _seed.DisposeAsync();

    [Theory]
    [InlineData(1, 0, 0)]
    [InlineData(10, 0, 5)]
    [InlineData(150, 50, 25)]
    public async Task GetFacts_IsOneCommand_WhateverTheAccountHolds(int ownedTrips, int sharedTrips, int itemsPerTrip)
    {
        var user = $"round-{Guid.NewGuid():N}";
        var email = $"{user}@example.test";
        await _seed.SeedLargeAccountAsync(user, email, ownedTrips, sharedTrips, itemsPerTrip, noiseShares: 20);
        for (var i = 0; i < 3; i++) await _seed.AddDraftAsync(user);

        var counting = new CountingConnectionFactory(new StubConnectionFactory(_fixture.ConnectionString));
        var repo = new DashboardReadRepository(counting, new SqlFileProvider());

        var facts = await repo.GetFactsAsync(user, email, Now, default);

        Assert.Equal(ownedTrips + sharedTrips, facts.Trips.Count);
        Assert.Equal(1, counting.Commands);
    }

    [Fact]
    public async Task AnAccountWithNoTrips_IsOneCommand()
    {
        var counting = new CountingConnectionFactory(new StubConnectionFactory(_fixture.ConnectionString));
        var repo = new DashboardReadRepository(counting, new SqlFileProvider());

        var facts = await repo.GetFactsAsync($"empty-{Guid.NewGuid():N}", null, Now, default);

        Assert.Empty(facts.Trips);
        Assert.Equal(1, counting.Commands);
    }

    [Theory]
    [InlineData(1, 0, 0)]
    [InlineData(10, 0, 5)]
    [InlineData(150, 50, 25)]
    public async Task FactsPlusNextUp_IsTwoCommands_WhateverTheAccountHolds(int ownedTrips, int sharedTrips, int itemsPerTrip)
    {
        var user = $"round-{Guid.NewGuid():N}";
        var email = $"{user}@example.test";
        await _seed.SeedLargeAccountAsync(user, email, ownedTrips, sharedTrips, itemsPerTrip, noiseShares: 20);

        var counting = new CountingConnectionFactory(new StubConnectionFactory(_fixture.ConnectionString));
        var repo = new DashboardReadRepository(counting, new SqlFileProvider());

        var facts = await repo.GetFactsAsync(user, email, Now, default);
        await repo.GetNextUpAsync(user, email, facts.Trips[0].TripId, Now, 3, default);

        Assert.Equal(2, counting.Commands);
    }

    [Fact]
    public async Task TheCountingFactory_CountsEveryExecutedCommand()
    {
        var counting = new CountingConnectionFactory(new StubConnectionFactory(_fixture.ConnectionString));
        await using var conn = await counting.CreateOpenConnectionAsync();

        await using (var first = conn.CreateCommand()) { first.CommandText = "SELECT 1"; await first.ExecuteScalarAsync(); }
        await using (var second = conn.CreateCommand()) { second.CommandText = "SELECT 2"; await second.ExecuteNonQueryAsync(); }
        await using (var third = conn.CreateCommand()) { third.CommandText = "SELECT 3"; await using var reader = await third.ExecuteReaderAsync(); }

        Assert.Equal(3, counting.Commands);
    }
}
