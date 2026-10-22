using Dapper;
using Npgsql;
using TripPlanner.Contracts.Notifications;
using TripPlanner.Contracts.Profile;
using TripPlanner.Database.Sql;
using TripPlanner.Database.Tests.Infrastructure;
using TripPlanner.Database.UserProfiles;
using Xunit;

namespace TripPlanner.Database.Tests.UserProfiles;

[Trait("Category", "DatabaseIntegration")]
[Collection(SharedPostgres.Name)]
public sealed class CurrencyPreferenceRepositoryTests
{
    private readonly UserProfileRepository _profiles;
    private readonly string _connectionString;

    public CurrencyPreferenceRepositoryTests(PostgresFixture fixture)
    {
        _connectionString = fixture.ConnectionString;
        _profiles = new UserProfileRepository(
            new StubConnectionFactory(fixture.ConnectionString),
            new SqlFileProvider());
    }

    [Fact]
    public async Task DefaultCurrency_IsUsdUntilUpdated_AndDoesNotChangeTripCurrency()
    {
        var userId = $"currency-profile-{Guid.NewGuid():N}";
        var tripId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var created = await _profiles.EnsureFromAuthenticatedUserAsync(
            userId, "Currency", "Traveler", "Currency Traveler", null, now);
        Assert.Equal("USD", created.DefaultCurrencyCode);

        await using (var connection = new NpgsqlConnection(_connectionString))
        {
            await connection.OpenAsync();
            await connection.ExecuteAsync(
                """
                INSERT INTO trips (trip_id, owner_user_id, name, start_date, end_date, currency_code)
                VALUES (@TripId, @UserId, 'Unchanged trip currency', DATE '2026-10-22', DATE '2026-10-23', 'GBP');
                """,
                new { TripId = tripId, UserId = userId });
        }

        var updated = await _profiles.UpdateAsync(
            userId,
            new UpdateUserProfileRequest(
                "Currency",
                "Traveler",
                "Currency Traveler",
                null,
                "UTC",
                MapProviders.Bing,
                NotificationPreferences.Default,
                new PersonalizationPreferences(),
                "EUR"),
            now.AddMinutes(1));

        Assert.Equal("EUR", updated!.DefaultCurrencyCode);
        Assert.Equal("EUR", (await _profiles.GetAsync(userId))!.DefaultCurrencyCode);

        await using var verify = new NpgsqlConnection(_connectionString);
        await verify.OpenAsync();
        Assert.Equal("GBP", await verify.QuerySingleAsync<string>(
            "SELECT currency_code FROM trips WHERE trip_id = @TripId",
            new { TripId = tripId }));
    }
}
