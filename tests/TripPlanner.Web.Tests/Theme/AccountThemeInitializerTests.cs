using Bunit;
using Bunit.TestDoubles;
using Microsoft.Extensions.DependencyInjection;
using TripPlanner.Contracts.Theme;
using TripPlanner.Web.Features.Theme;
using Xunit;

namespace TripPlanner.Web.Tests.Theme;

public class AccountThemeInitializerTests : BunitContext
{
    private void Configure(string chosenMode, IThemePreferenceApiClient client)
    {
        JSInterop.SetupVoid("tripPlannerTheme.applyTheme", _ => true).SetVoidResult();
        JSInterop.Setup<string>("tripPlannerTheme.getChosenMode").SetResult(chosenMode);
        this.AddAuthorization().SetAuthorized("traveler");
        Services.AddScoped<ThemeStateService>();
        Services.AddSingleton(client);
        Services.AddScoped<AccountThemeInitializer>();
    }

    [Theory]
    [InlineData("light", TripPlanner.Contracts.Theme.ThemeMode.Dark, "dark")]
    [InlineData("dark", TripPlanner.Contracts.Theme.ThemeMode.Light, "light")]
    [InlineData("dark", TripPlanner.Contracts.Theme.ThemeMode.System, "system")]
    public async Task AccountPreferenceOverridesAStaleCookieAndRewritesIt(string cookieMode, TripPlanner.Contracts.Theme.ThemeMode account, string expected)
    {
        Configure(cookieMode, new FixedClient(new ThemePreferenceResponse(account, ThemePreferenceSource.AccountPreference, DateTimeOffset.UtcNow)));

        await Services.GetRequiredService<AccountThemeInitializer>().InitializeAsync();

        var state = Services.GetRequiredService<ThemeStateService>();
        Assert.Equal(expected, state.CurrentMode.ToCssValue());
        Assert.Equal(ThemeModeSource.AccountPreference, state.Source);
        // The account source makes themeMode.js rewrite the cookie.
        var call = Assert.Single(JSInterop.Invocations, i => i.Identifier == "tripPlannerTheme.applyTheme");
        Assert.Equal([expected, "accountPreference", false], call.Arguments.Take(3));
    }

    [Fact]
    public async Task WithoutAnAccountPreferenceTheDeviceChoiceIsKept()
    {
        Configure("dark", new FixedClient(null));

        await Services.GetRequiredService<AccountThemeInitializer>().InitializeAsync();

        var state = Services.GetRequiredService<ThemeStateService>();
        Assert.Equal(TripPlanner.Web.Features.Theme.ThemeMode.Dark, state.CurrentMode);
        Assert.Equal(ThemeModeSource.DeviceBrowser, state.Source);
        Assert.DoesNotContain(JSInterop.Invocations, i => i.Identifier == "tripPlannerTheme.applyTheme");
    }

    [Fact]
    public async Task AnUnrecognizedDeviceValueMeansSystem()
    {
        Configure("sepia", new FixedClient(null));

        await Services.GetRequiredService<AccountThemeInitializer>().InitializeAsync();

        Assert.Equal(TripPlanner.Web.Features.Theme.ThemeMode.System, Services.GetRequiredService<ThemeStateService>().CurrentMode);
    }

    private sealed class FixedClient(ThemePreferenceResponse? response) : IThemePreferenceApiClient
    {
        public Task<ThemePreferenceResponse?> GetAsync(CancellationToken cancellationToken = default) => Task.FromResult(response);
        public Task<ThemePreferenceResponse> SaveAsync(TripPlanner.Contracts.Theme.ThemeMode mode, CancellationToken cancellationToken = default)
            => Task.FromResult(new ThemePreferenceResponse(mode, ThemePreferenceSource.AccountPreference, DateTimeOffset.UtcNow));
    }
}
