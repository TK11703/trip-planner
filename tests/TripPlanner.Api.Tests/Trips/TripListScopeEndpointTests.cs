using System.Net;
using System.Net.Http.Json;
using Dapper;
using TripPlanner.Contracts.Trips;
using TripPlanner.Api.Tests.Infrastructure;
using Xunit;

namespace TripPlanner.Api.Tests.Trips;

[Trait("Category", "DatabaseIntegration")]
[Collection(PostgresApiFactory.ApiPostgresCollectionName)]
public sealed class TripListScopeEndpointTests
{
    private readonly PostgresApiFactory _factory;

    public TripListScopeEndpointTests(PostgresApiFactory factory) => _factory = factory;

    [Theory]
    [InlineData("")]
    [InlineData("bogus")]
    [InlineData("Owned")]
    [InlineData("0")]
    public async Task InvalidScopeTokensAreRejected(string scope)
    {
        using var client = CreateClient($"scope-user-{Guid.NewGuid():N}");
        using var response = await client.GetAsync($"/api/trips?scope={Uri.EscapeDataString(scope)}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RepeatedScopeIsRejectedRatherThanSelectingAnArbitraryValue()
    {
        using var client = CreateClient($"scope-user-{Guid.NewGuid():N}");

        using var response = await client.GetAsync("/api/trips?scope=owned&scope=shared");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("?q=first&q=second")]
    [InlineData("?from=2026-04-01&from=2026-04-02")]
    [InlineData("?from=04-01-2026")]
    [InlineData("?to=2026-02-30")]
    [InlineData("?from=2026-04-10&to=2026-04-01")]
    [InlineData("?q=xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx")]
    public async Task InvalidTripFiltersAreRejected(string query)
    {
        using var client = CreateClient($"filter-user-{Guid.NewGuid():N}");

        using var response = await client.GetAsync("/api/trips" + query);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task OwnedScopeUsesAuthenticatedClaimRatherThanRequestIdentity()
    {
        var caller = $"scope-user-{Guid.NewGuid():N}";
        var other = $"scope-user-{Guid.NewGuid():N}";
        var callerTrip = await SeedAsync(caller, "Caller");
        await SeedAsync(other, "Other");
        using var client = CreateClient(caller);

        using var response = await client.GetAsync("/api/trips?scope=owned&page=1&pageSize=50");

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<TripPlanner.Contracts.Trips.TripListResponse>();
        Assert.NotNull(result);
        Assert.Equal([callerTrip], result.Trips.Select(trip => trip.TripId));
        Assert.True(result.Trips[0].IsOwner);
    }

    [Fact]
    public async Task ExplicitAccessibleScopeRetainsTheExistingDefaultAudience()
    {
        var caller = $"scope-user-{Guid.NewGuid():N}";
        var other = $"scope-user-{Guid.NewGuid():N}";
        var owned = await SeedAsync(caller, "Owned");
        var shared = await SeedAsync(other, "Shared");
        await using (var connection = await _factory.OpenAsync())
        {
            await connection.ExecuteAsync(
                """
                INSERT INTO trip_shares (trip_id, member_user_id, access_level, created_by_user_id)
                VALUES (@shared, @caller, 'viewer', @other);
                """, new { shared, caller, other });
        }

        using var client = CreateClient(caller);
        var defaultList = await client.GetFromJsonAsync<TripListResponse>("/api/trips?page=1&pageSize=50");
        var explicitList = await client.GetFromJsonAsync<TripListResponse>("/api/trips?scope=accessible&page=1&pageSize=50");

        Assert.NotNull(defaultList);
        Assert.NotNull(explicitList);
        Assert.Equal(new[] { owned, shared }.OrderBy(id => id), defaultList.Trips.Select(trip => trip.TripId).OrderBy(id => id));
        Assert.Equal(defaultList.Trips.Select(trip => trip.TripId), explicitList.Trips.Select(trip => trip.TripId));
    }

    [Fact]
    public async Task SharedScopeMatchesOnlyEmailFromAuthenticatedClaimsAndCoercesPaging()
    {
        var caller = $"scope-user-{Guid.NewGuid():N}";
        var unrelated = $"scope-user-{Guid.NewGuid():N}";
        var owner = $"scope-user-{Guid.NewGuid():N}";
        var email = $"scope-{Guid.NewGuid():N}@example.test";
        var shared = await SeedAsync(owner, "Email share");
        var owned = await SeedAsync(caller, "Caller owned");
        await using (var connection = await _factory.OpenAsync())
        {
            await connection.ExecuteAsync(
                """
                INSERT INTO trip_shares (trip_id, member_user_id, member_email, access_level, created_by_user_id)
                VALUES (@shared, @unrelated, upper(@email), 'viewer', @owner);
                """, new { shared, unrelated, email, owner });
        }

        using var client = CreateClient(caller);
        client.DefaultRequestHeaders.Add(TestAuthHandler.TestEmailHeader, email);
        using var response = await client.GetAsync("/api/trips?scope=shared&page=0&pageSize=100&ownerUserId=" + unrelated);

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<TripListResponse>();
        Assert.NotNull(result);
        Assert.Equal(1, result.Page);
        Assert.Equal(50, result.PageSize);
        Assert.Equal([shared], result.Trips.Select(trip => trip.TripId));
        Assert.DoesNotContain(owned, result.Trips.Select(trip => trip.TripId));
    }

    [Fact]
    public async Task SearchDateRangeAndScopeFilterBeforeCountingAndPagination()
    {
        var caller = $"filter-user-{Guid.NewGuid():N}";
        var otherOwner = $"filter-user-{Guid.NewGuid():N}";
        var ownedMatch = await SeedAsync(caller, "Kyoto spring", "Cherry blossoms in Kyoto",
            new DateOnly(2026, 4, 1), new DateOnly(2026, 4, 10));
        var literalWildcardMatch = await SeedAsync(caller, "100% bonus", null,
            new DateOnly(2026, 4, 1), new DateOnly(2026, 4, 10));
        await SeedAsync(caller, "100X bonus", null,
            new DateOnly(2026, 4, 1), new DateOnly(2026, 4, 10));
        await SeedAsync(caller, "Kyoto later", "Cherry blossoms in Kyoto",
            new DateOnly(2026, 4, 16), new DateOnly(2026, 4, 20));
        var sharedMatch = await SeedAsync(otherOwner, "Kyoto shared", "A shared Kyoto trip",
            new DateOnly(2026, 4, 8), new DateOnly(2026, 4, 12));
        var privateTrip = await SeedAsync(otherOwner, "Kyoto private", "A private Kyoto trip",
            new DateOnly(2026, 4, 8), new DateOnly(2026, 4, 12));
        await using (var connection = await _factory.OpenAsync())
        {
            await connection.ExecuteAsync(
                """
                INSERT INTO trip_shares (trip_id, member_user_id, access_level, created_by_user_id)
                VALUES (@sharedMatch, @caller, 'viewer', @otherOwner);
                """, new { sharedMatch, caller, otherOwner });
        }

        using var client = CreateClient(caller);
        var owned = await client.GetFromJsonAsync<TripListResponse>(
            "/api/trips?scope=owned&q=cherry&from=2026-04-05&to=2026-04-15&page=1&pageSize=1");
        var ownedSecondPage = await client.GetFromJsonAsync<TripListResponse>(
            "/api/trips?scope=owned&q=cherry&from=2026-04-05&to=2026-04-15&page=2&pageSize=1");
        var shared = await client.GetFromJsonAsync<TripListResponse>(
            "/api/trips?scope=shared&q=Kyoto&from=2026-04-05&to=2026-04-15");
        var escapedSearch = await client.GetFromJsonAsync<TripListResponse>(
            "/api/trips?scope=owned&q=100%25");

        Assert.NotNull(owned);
        Assert.Equal([ownedMatch], owned.Trips.Select(trip => trip.TripId));
        Assert.Equal(1, owned.TotalCount);
        Assert.NotNull(ownedSecondPage);
        Assert.Empty(ownedSecondPage.Trips);
        Assert.Equal(1, ownedSecondPage.TotalCount);
        Assert.NotNull(shared);
        Assert.Equal([sharedMatch], shared.Trips.Select(trip => trip.TripId));
        Assert.DoesNotContain(privateTrip, shared.Trips.Select(trip => trip.TripId));
        Assert.NotNull(escapedSearch);
        Assert.Equal([literalWildcardMatch], escapedSearch.Trips.Select(trip => trip.TripId));
    }

    [Fact]
    public async Task ScopeEndpointPreservesAuthenticationAndConfiguredScopeFailures()
    {
        using var anonymous = _factory.CreateClient();
        using var unauthenticatedResponse = await anonymous.GetAsync("/api/trips?scope=owned");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthenticatedResponse.StatusCode);

        using var authenticated = _factory.CreateClient();
        authenticated.DefaultRequestHeaders.Add(TestAuthHandler.TestUserHeader, $"scope-user-{Guid.NewGuid():N}");
        authenticated.DefaultRequestHeaders.Add(TestAuthHandler.TestScopeHeader, "openid profile");
        using var forbiddenResponse = await authenticated.GetAsync("/api/trips?scope=owned");
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenResponse.StatusCode);
    }

    private HttpClient CreateClient(string userId)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.TestUserHeader, userId);
        client.DefaultRequestHeaders.Add(TestAuthHandler.TestScopeHeader, "access_as_user");
        return client;
    }

    private async Task<Guid> SeedAsync(
        string owner,
        string name,
        string? description = null,
        DateOnly? startDate = null,
        DateOnly? endDate = null)
    {
        var tripId = Guid.NewGuid();
        await using var connection = await _factory.OpenAsync();
        await connection.ExecuteAsync(
            """
            INSERT INTO trips (trip_id, owner_user_id, name, description, start_date, end_date)
            VALUES (@tripId, @owner, @name, CAST(@description AS text), CAST(@startDate AS date), CAST(@endDate AS date));
            """, new
            {
                tripId,
                owner,
                name,
                description,
                startDate = startDate ?? new DateOnly(2026, 7, 10),
                endDate = endDate ?? new DateOnly(2026, 7, 20)
            });
        return tripId;
    }
}
