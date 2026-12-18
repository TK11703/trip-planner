using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TripPlanner.Api.Tests.Infrastructure;
using TripPlanner.Contracts.Theme;
using TripPlanner.Database.ThemePreferences;
using Xunit;

namespace TripPlanner.Api.Tests.ThemePreferences;

public class ThemePreferenceEndpointTests
{
    [Fact]
    public async Task Get_ReturnsNoContent_WhenNoPreferenceExists()
    {
        await using var factory = new ThemePreferenceApiFactory();
        var client = factory.CreateClient();
        client.AddTestUserHeaders(TestUsers.UserA);

        var response = await client.GetAsync("/api/theme-preference");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Put_ThenGet_ReturnsCurrentUsersPreferenceOnly()
    {
        await using var factory = new ThemePreferenceApiFactory();
        var client = factory.CreateClient();
        client.AddTestUserHeaders(TestUsers.UserA);

        var put = await client.PutAsJsonAsync("/api/theme-preference", new UpdateThemePreferenceRequest(ThemeMode.Dark));
        put.EnsureSuccessStatusCode();
        var saved = await put.Content.ReadFromJsonAsync<ThemePreferenceResponse>();

        Assert.Equal(ThemeMode.Dark, saved!.ThemeMode);
        Assert.Equal(ThemePreferenceSource.AccountPreference, saved.Source);

        client.AddTestUserHeaders(TestUsers.UserB);
        var other = await client.GetAsync("/api/theme-preference");
        Assert.Equal(HttpStatusCode.NoContent, other.StatusCode);
    }

    [Theory]
    [InlineData(ThemeMode.Light, "light")]
    [InlineData(ThemeMode.Dark, "dark")]
    [InlineData(ThemeMode.System, "system")]
    public async Task Put_AcceptsEveryMode_AndGetReturnsItAsLowercaseJson(ThemeMode mode, string wire)
    {
        await using var factory = new ThemePreferenceApiFactory();
        var client = factory.CreateClient();
        client.AddTestUserHeaders(TestUsers.UserA);

        var put = await client.PutAsJsonAsync("/api/theme-preference", new UpdateThemePreferenceRequest(mode));
        put.EnsureSuccessStatusCode();

        var get = await client.GetAsync("/api/theme-preference");
        get.EnsureSuccessStatusCode();
        var body = await get.Content.ReadAsStringAsync();
        Assert.Contains($"\"themeMode\":\"{wire}\"", body);
        Assert.Equal(mode, (await get.Content.ReadFromJsonAsync<ThemePreferenceResponse>())!.ThemeMode);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"themeMode\":null}")]
    public async Task Put_RejectsAMissingMode(string json)
    {
        await using var factory = new ThemePreferenceApiFactory();
        var client = factory.CreateClient();
        client.AddTestUserHeaders(TestUsers.UserA);

        var response = await client.PutAsync("/api/theme-preference", new StringContent(json, System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Put_ThenSwitchingToSystem_ReplacesTheEarlierChoice()
    {
        await using var factory = new ThemePreferenceApiFactory();
        var client = factory.CreateClient();
        client.AddTestUserHeaders(TestUsers.UserA);
        (await client.PutAsJsonAsync("/api/theme-preference", new UpdateThemePreferenceRequest(ThemeMode.Dark))).EnsureSuccessStatusCode();

        (await client.PutAsJsonAsync("/api/theme-preference", new UpdateThemePreferenceRequest(ThemeMode.System))).EnsureSuccessStatusCode();

        var current = await client.GetFromJsonAsync<ThemePreferenceResponse>("/api/theme-preference");
        Assert.Equal(ThemeMode.System, current!.ThemeMode);
    }

    [Fact]
    public async Task AnonymousRequests_AreUnauthorized()
    {
        await using var factory = new ThemePreferenceApiFactory();
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/theme-preference");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private sealed class ThemePreferenceApiFactory : TestApiFactory
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services =>
            {
                Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.RemoveAll<IThemePreferenceRepository>(services);
                services.AddSingleton<IThemePreferenceRepository, InMemoryThemePreferenceRepository>();
            });
        }
    }

    private sealed class InMemoryThemePreferenceRepository : IThemePreferenceRepository
    {
        private readonly Dictionary<string, ThemePreferenceRecord> _records = new(StringComparer.Ordinal);

        public Task<ThemePreferenceRecord?> GetAsync(string travelerId, CancellationToken cancellationToken = default)
            => Task.FromResult(_records.TryGetValue(travelerId, out var record) ? record : null);

        public Task<ThemePreferenceRecord> UpsertAsync(string travelerId, ThemeMode themeMode, DateTimeOffset nowUtc, CancellationToken cancellationToken = default)
        {
            var created = _records.TryGetValue(travelerId, out var existing) ? existing.CreatedAtUtc : nowUtc;
            var record = new ThemePreferenceRecord(travelerId, themeMode, created, nowUtc);
            _records[travelerId] = record;
            return Task.FromResult(record);
        }
    }
}
