using System.Net;
using System.Net.Http.Json;
using Dapper;
using TripPlanner.Api.Tests.Infrastructure;
using TripPlanner.Contracts.Notifications;
using TripPlanner.Contracts.Profile;
using TripPlanner.Contracts.Timeline;
using TripPlanner.Contracts.Trips;
using Xunit;

namespace TripPlanner.Api.Tests.Trips;

[Trait("Category", "DatabaseIntegration")]
[Collection(PostgresApiFactory.ApiPostgresCollectionName)]
public sealed class TripCurrencyTests(PostgresApiFactory factory)
{
    private static readonly DateOnly StartDate = new(2026, 11, 10);
    private static readonly DateOnly EndDate = new(2026, 11, 15);

    [Fact]
    public async Task CreateTrip_UsesAuthenticatedUsersDefaultWhenCurrencyIsOmitted()
    {
        var userId = $"currency-trip-{Guid.NewGuid():N}";
        var client = ClientFor(userId);
        var profileResponse = await client.PutAsJsonAsync(
            "/api/profile",
            new UpdateUserProfileRequest(
                "Currency",
                "Traveler",
                "Currency Traveler",
                "currency@example.test",
                "UTC",
                MapProviders.Bing,
                NotificationPreferences.Default,
                new PersonalizationPreferences(),
                "EUR"));
        Assert.Equal(HttpStatusCode.OK, profileResponse.StatusCode);

        var createResponse = await client.PostAsJsonAsync(
            "/api/trips",
            new CreateTripRequest("Currency-default trip", null, StartDate, EndDate));

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<CreateTripResponse>();
        Assert.Equal("EUR", created!.CurrencyCode);
        var timeline = await client.GetFromJsonAsync<TripTimelineResponse>($"/api/trips/{created.TripId}/timeline");
        Assert.Equal("EUR", timeline!.CurrencyCode);
    }

    [Fact]
    public async Task CurrencyChangeWithZeroCostRequiresConfirmationAndPreservesAmount()
    {
        var ownerId = $"currency-trip-{Guid.NewGuid():N}";
        var tripId = await SeedTripWithZeroCostAsync(ownerId);
        var client = ClientFor(ownerId);
        var update = new UpdateTripRequest("Zero-cost trip", null, StartDate, EndDate, "EUR");

        var unconfirmed = await client.PutAsJsonAsync($"/api/trips/{tripId}", update);

        Assert.Equal(HttpStatusCode.BadRequest, unconfirmed.StatusCode);
        Assert.Equal("USD", await ReadTripCurrencyAsync(tripId));
        Assert.Equal(0m, await ReadEstimatedCostAsync(tripId));

        var confirmed = await client.PutAsJsonAsync(
            $"/api/trips/{tripId}",
            update with { ConfirmCurrencyChangeWithCosts = true });

        Assert.Equal(HttpStatusCode.OK, confirmed.StatusCode);
        Assert.Equal("EUR", await ReadTripCurrencyAsync(tripId));
        Assert.Equal(0m, await ReadEstimatedCostAsync(tripId));
    }

    [Fact]
    public async Task NonOwnerCannotChangeTripCurrency()
    {
        var ownerId = $"currency-trip-{Guid.NewGuid():N}";
        var tripId = await SeedTripWithZeroCostAsync(ownerId);
        var response = await ClientFor($"currency-other-{Guid.NewGuid():N}").PutAsJsonAsync(
            $"/api/trips/{tripId}",
            new UpdateTripRequest("Unauthorized", null, StartDate, EndDate, "JPY", true));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("USD", await ReadTripCurrencyAsync(tripId));
        Assert.Equal(0m, await ReadEstimatedCostAsync(tripId));
    }

    private HttpClient ClientFor(string userId)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.TestUserHeader, userId);
        client.DefaultRequestHeaders.Add(TestAuthHandler.TestScopeHeader, "access_as_user");
        return client;
    }

    private async Task<Guid> SeedTripWithZeroCostAsync(string ownerId)
    {
        var tripId = Guid.NewGuid();
        await using var connection = await factory.OpenAsync();
        await connection.ExecuteAsync(
            """
            INSERT INTO trips (trip_id, owner_user_id, name, start_date, end_date)
            VALUES (@TripId, @OwnerId, 'Zero-cost trip', @StartDate, @EndDate);

            INSERT INTO tracked_items (
                tracked_item_id, trip_id, owner_user_id, item_type, title,
                starts_at, start_local, start_time_zone_id, estimated_cost)
            VALUES (
                @ItemId, @TripId, @OwnerId, 'activity', 'Free activity',
                TIMESTAMPTZ '2026-11-11 12:00:00Z', TIMESTAMP '2026-11-11 12:00:00', 'UTC', 0);
            """,
            new { TripId = tripId, OwnerId = ownerId, ItemId = Guid.NewGuid(), StartDate, EndDate });
        return tripId;
    }

    private async Task<string> ReadTripCurrencyAsync(Guid tripId)
    {
        await using var connection = await factory.OpenAsync();
        return await connection.QuerySingleAsync<string>(
            "SELECT currency_code FROM trips WHERE trip_id = @TripId",
            new { TripId = tripId });
    }

    private async Task<decimal> ReadEstimatedCostAsync(Guid tripId)
    {
        await using var connection = await factory.OpenAsync();
        return await connection.QuerySingleAsync<decimal>(
            "SELECT estimated_cost FROM tracked_items WHERE trip_id = @TripId",
            new { TripId = tripId });
    }
}
