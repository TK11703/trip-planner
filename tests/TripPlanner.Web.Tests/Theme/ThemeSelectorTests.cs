using Bunit;
using Bunit.TestDoubles;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Identity.Client;
using Microsoft.Identity.Web;
using TripPlanner.Contracts.Theme;
using TripPlanner.Web.Components.Layout;
using TripPlanner.Web.Features.Theme;
using Xunit;

namespace TripPlanner.Web.Tests.Theme;

public class ThemeSelectorTests : BunitContext
{
    [Theory]
    [InlineData("light", "Light", "dark")]
    [InlineData("dark", "Dark", "light")]
    public async Task ThemeSelector_ShowsCurrentThemeAndSwitchesToTheOtherTheme(string initialMode, string currentName, string targetName)
    {
        JSInterop.SetupVoid("tripPlannerTheme.applyTheme", _ => true);
        JSInterop.Setup<string>("tripPlannerTheme.getAppliedMode").SetResult(initialMode);
        this.AddAuthorization().SetNotAuthorized();
        Services.AddScoped<ThemeStateService>();
        var client = new RecordingThemePreferenceApiClient();
        Services.AddSingleton<IThemePreferenceApiClient>(client);
        Services.AddScoped<AccountThemeInitializer>();

        var cut = Render<ThemeSelector>();

        var button = Assert.Single(cut.FindAll("button"));
        Assert.Equal($"Current theme: {currentName}. Switch to {targetName} theme.", button.GetAttribute("title"));
        Assert.Equal(button.GetAttribute("title"), button.GetAttribute("aria-label"));
        Assert.NotNull(button.QuerySelector("svg[aria-hidden='true']"));
        Assert.True(string.IsNullOrWhiteSpace(button.TextContent));
        Assert.Contains("aria-label=\"Theme preference\"", cut.Markup);

        await button.ClickAsync();

        var expected = initialMode == "light" ? TripPlanner.Contracts.Theme.ThemeMode.Dark : TripPlanner.Contracts.Theme.ThemeMode.Light;
        Assert.Equal(expected, Assert.Single(client.SavedModes));
        Assert.Equal(expected.ToString(), Services.GetRequiredService<ThemeStateService>().CurrentMode.ToString());
        Assert.StartsWith($"Current theme: {expected}.", cut.Find("button").GetAttribute("title"));
        await cut.Find("button").ClickAsync();
        Assert.Equal(2, client.SavedModes.Count);
        Assert.NotEqual(client.SavedModes[0], client.SavedModes[1]);
    }

    [Fact]
    public async Task ThemeSelector_FailedSaveKeepsCurrentThemeAndAllowsRetry()
    {
        JSInterop.SetupVoid("tripPlannerTheme.applyTheme", _ => true);
        JSInterop.Setup<string>("tripPlannerTheme.getAppliedMode").SetResult("light");
        this.AddAuthorization().SetAuthorized("traveler");
        Services.AddScoped<ThemeStateService>();
        Services.AddSingleton<IThemePreferenceApiClient>(new ThrowingThemePreferenceApiClient(new HttpRequestException("offline")));
        Services.AddScoped<AccountThemeInitializer>();
        var cut = Render<ThemeSelector>();

        await cut.Find("button").ClickAsync();

        Assert.Equal(TripPlanner.Web.Features.Theme.ThemeMode.Light, Services.GetRequiredService<ThemeStateService>().CurrentMode);
        Assert.Contains("couldn't save", cut.Find("[aria-live='polite']").TextContent);
        Assert.False(cut.Find("button").HasAttribute("disabled"));
    }

    [Fact]
    public void ThemeSelector_SurvivesTokenChallengeWhenLoadingAccountPreference()
    {
        // A resumed circuit on a process that lost its token cache throws a challenge from the
        // preference lookup; the footer widget must fall back to the browser theme instead of
        // tearing down the whole circuit.
        JSInterop.SetupVoid("tripPlannerTheme.applyTheme", _ => true);
        var getApplied = JSInterop.Setup<string>("tripPlannerTheme.getAppliedMode");
        getApplied.SetResult("dark");
        this.AddAuthorization().SetAuthorized("traveler");
        Services.AddScoped<ThemeStateService>();
        Services.AddSingleton<IThemePreferenceApiClient>(new ThrowingThemePreferenceApiClient(
            new MicrosoftIdentityWebChallengeUserException(
                new MsalUiRequiredException("invalid_grant", "interaction required"), ["api://trip-planner/access_as_user"])));
        Services.AddScoped<AccountThemeInitializer>();

        var cut = Render<ThemeSelector>();

        cut.WaitForAssertion(() => Assert.DoesNotContain("theme-selector-loading", cut.Markup, StringComparison.Ordinal));
        Assert.Single(getApplied.Invocations);
        Assert.Equal(TripPlanner.Web.Features.Theme.ThemeMode.Dark, Services.GetRequiredService<ThemeStateService>().CurrentMode);
    }

    private sealed class ThrowingThemePreferenceApiClient : IThemePreferenceApiClient
    {
        private readonly Exception _failure;
        public ThrowingThemePreferenceApiClient(Exception failure) => _failure = failure;
        public Task<ThemePreferenceResponse?> GetAsync(CancellationToken cancellationToken = default) => Task.FromException<ThemePreferenceResponse?>(_failure);
        public Task<ThemePreferenceResponse> SaveAsync(TripPlanner.Contracts.Theme.ThemeMode mode, CancellationToken cancellationToken = default) => Task.FromException<ThemePreferenceResponse>(_failure);
    }

    private sealed class RecordingThemePreferenceApiClient : IThemePreferenceApiClient
    {
        public List<TripPlanner.Contracts.Theme.ThemeMode> SavedModes { get; } = [];
        public Task<ThemePreferenceResponse?> GetAsync(CancellationToken cancellationToken = default) => Task.FromResult<ThemePreferenceResponse?>(null);
        public Task<ThemePreferenceResponse> SaveAsync(TripPlanner.Contracts.Theme.ThemeMode mode, CancellationToken cancellationToken = default)
        {
            SavedModes.Add(mode);
            return Task.FromResult(new ThemePreferenceResponse(mode, ThemePreferenceSource.AccountPreference, DateTimeOffset.UtcNow));
        }
    }
}
