using System.Net;
using System.Net.Http.Json;
using TripPlanner.Api.Tests.Infrastructure;
using TripPlanner.Contracts.Profile;

namespace TripPlanner.Api.Tests.UserProfiles;

public sealed class CurrencyPreferenceTests
{
    [Fact]
    public async Task ProfileCurrency_CanBeSavedAndReadBack()
    {
        await using var factory = new ProfileApiFactory();
        var client = factory.CreateClient();
        client.AddProfileTestUserHeaders();
        _ = await client.GetFromJsonAsync<UserProfileResponse>("/api/profile");

        var update = await client.PutAsJsonAsync("/api/profile", Request(defaultCurrencyCode: "eur"));
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);

        var profile = await client.GetFromJsonAsync<UserProfileResponse>("/api/profile");
        Assert.Equal("EUR", profile!.DefaultCurrencyCode);
    }

    [Fact]
    public async Task ProfileCurrency_RejectsUnsupportedCodeWithoutChangingSavedValue()
    {
        await using var factory = new ProfileApiFactory();
        var client = factory.CreateClient();
        client.AddProfileTestUserHeaders();
        _ = await client.GetFromJsonAsync<UserProfileResponse>("/api/profile");
        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync(
            "/api/profile", Request(defaultCurrencyCode: "CAD"))).StatusCode);

        var invalid = await client.PutAsJsonAsync("/api/profile", Request(defaultCurrencyCode: "XYZ"));
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);

        var profile = await client.GetFromJsonAsync<UserProfileResponse>("/api/profile");
        Assert.Equal("CAD", profile!.DefaultCurrencyCode);
    }

    [Fact]
    public async Task ProfileCurrency_IsIsolatedBetweenAuthenticatedUsers()
    {
        await using var factory = new ProfileApiFactory();
        var client = factory.CreateClient();
        client.AddProfileTestUserHeaders(userId: "currency-user-a");
        _ = await client.GetFromJsonAsync<UserProfileResponse>("/api/profile");
        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync(
            "/api/profile", Request(defaultCurrencyCode: "JPY"))).StatusCode);

        client.AddProfileTestUserHeaders(userId: "currency-user-b");
        var otherProfile = await client.GetFromJsonAsync<UserProfileResponse>("/api/profile");
        Assert.Equal("USD", otherProfile!.DefaultCurrencyCode);

        client.AddProfileTestUserHeaders(userId: "currency-user-a");
        var originalProfile = await client.GetFromJsonAsync<UserProfileResponse>("/api/profile");
        Assert.Equal("JPY", originalProfile!.DefaultCurrencyCode);
    }

    private static UpdateUserProfileRequest Request(string defaultCurrencyCode)
        => new(
            "Avery",
            "Traveler",
            "Avery Traveler",
            "avery@example.test",
            "UTC",
            MapProviders.Bing,
            NotificationPreferences.Default,
            new PersonalizationPreferences(),
            defaultCurrencyCode);
}
