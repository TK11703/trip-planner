using Dapper;
using Npgsql;
using TripPlanner.Contracts.Trips;
using TripPlanner.Database.Sql;
using TripPlanner.Database.Tests.Infrastructure;
using TripPlanner.Database.Trips;
using Xunit;

namespace TripPlanner.Database.Tests.Trips;

[Trait("Category", "DatabaseIntegration")]
[Collection(SharedPostgres.Name)]
public sealed class TripCurrencyTests
{
    private readonly TripCommandRepository _commands;
    private readonly string _connectionString;

    public TripCurrencyTests(PostgresFixture fixture)
    {
        _connectionString = fixture.ConnectionString;
        _commands = new TripCommandRepository(
            new StubConnectionFactory(fixture.ConnectionString),
            new SqlFileProvider());
    }

    [Fact]
    public async Task CurrencyChangeRequiresConfirmationWhenCostExistsAndNeverChangesAmount()
    {
        var ownerId = $"currency-trip-{Guid.NewGuid():N}";
        var tripId = await CreateTripAsync(ownerId);
        await SeedZeroCostItemAsync(ownerId, tripId);
        var request = Update("EUR");

        var pending = await _commands.UpdateAsync(ownerId, tripId, request, CancellationToken.None);

        Assert.True(pending.RequiresCurrencyConfirmation);
        Assert.Equal(0, pending.AffectedRows);
        Assert.Equal("USD", await ReadCurrencyAsync(tripId));
        Assert.Equal(0m, await ReadEstimatedCostAsync(tripId));

        var confirmed = await _commands.UpdateAsync(
            ownerId,
            tripId,
            request with { ConfirmCurrencyChangeWithCosts = true },
            CancellationToken.None);

        Assert.False(confirmed.RequiresCurrencyConfirmation);
        Assert.Equal(1, confirmed.AffectedRows);
        Assert.Equal("EUR", await ReadCurrencyAsync(tripId));
        Assert.Equal(0m, await ReadEstimatedCostAsync(tripId));
    }

    [Fact]
    public async Task CurrencyChangeWithoutCostsDoesNotRequireConfirmation()
    {
        var ownerId = $"currency-trip-{Guid.NewGuid():N}";
        var tripId = await CreateTripAsync(ownerId);

        var result = await _commands.UpdateAsync(ownerId, tripId, Update("JPY"), CancellationToken.None);

        Assert.False(result.RequiresCurrencyConfirmation);
        Assert.Equal(1, result.AffectedRows);
        Assert.Equal("JPY", await ReadCurrencyAsync(tripId));
    }

    private async Task<Guid> CreateTripAsync(string ownerId)
        => await _commands.InsertAsync(
            ownerId,
            new CreateTripRequest("Currency trip", null, new DateOnly(2026, 11, 10), new DateOnly(2026, 11, 15)),
            DateTimeOffset.UtcNow,
            CancellationToken.None);

    private async Task SeedZeroCostItemAsync(string ownerId, Guid tripId)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();
        await connection.ExecuteAsync(
            """
            INSERT INTO tracked_items (
                trip_id, owner_user_id, item_type, title, starts_at,
                start_local, start_time_zone_id, estimated_cost)
            VALUES (
                @TripId, @OwnerId, 'activity', 'Free activity',
                TIMESTAMPTZ '2026-11-11 12:00:00Z', TIMESTAMP '2026-11-11 12:00:00', 'UTC', 0);
            """,
            new { TripId = tripId, OwnerId = ownerId });
    }

    private async Task<string> ReadCurrencyAsync(Guid tripId)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();
        return await connection.QuerySingleAsync<string>(
            "SELECT currency_code FROM trips WHERE trip_id = @TripId",
            new { TripId = tripId });
    }

    private async Task<decimal> ReadEstimatedCostAsync(Guid tripId)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();
        return await connection.QuerySingleAsync<decimal>(
            "SELECT estimated_cost FROM tracked_items WHERE trip_id = @TripId",
            new { TripId = tripId });
    }

    private static UpdateTripRequest Update(string currencyCode)
        => new("Currency trip", null, new DateOnly(2026, 11, 10), new DateOnly(2026, 11, 15), currencyCode);
}
