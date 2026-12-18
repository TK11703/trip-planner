using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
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
    private const string ApplyTheme = "tripPlannerTheme.applyTheme";

    private void Configure(string chosenMode, IThemePreferenceApiClient client, bool signedIn)
    {
        JSInterop.SetupVoid(ApplyTheme, _ => true).SetVoidResult();
        JSInterop.Setup<string>("tripPlannerTheme.getChosenMode").SetResult(chosenMode);
        var auth = this.AddAuthorization();
        if (signedIn) auth.SetAuthorized("traveler"); else auth.SetNotAuthorized();
        Services.AddScoped<ThemeStateService>();
        Services.AddSingleton(client);
        Services.AddScoped<AccountThemeInitializer>();
    }

    private static ChangeEventArgs Checked() => new() { Value = true };

    private ThemeStateService State => Services.GetRequiredService<ThemeStateService>();

    [Theory]
    [InlineData("light", "light")]
    [InlineData("dark", "dark")]
    [InlineData("system", "system")]
    [InlineData("sepia", "system")]
    public void ShowsThreeNamedOptionsWithTheChosenModeChecked(string chosen, string expectedChecked)
    {
        Configure(chosen, new RecordingClient(), signedIn: false);

        var cut = Render<ThemeSelector>();

        var group = cut.Find("[role='radiogroup']");
        Assert.Equal("Theme preference", group.GetAttribute("aria-label"));
        var radios = cut.FindAll("input[type='radio'][name='theme-mode']");
        Assert.Equal(["system", "light", "dark"], radios.Select(r => r.GetAttribute("value")));
        Assert.Equal([expectedChecked], radios.Where(r => r.HasAttribute("checked")).Select(r => r.GetAttribute("value")));
        foreach (var radio in radios)
        {
            var label = cut.Find($"label[for='{radio.Id}']");
            Assert.False(string.IsNullOrWhiteSpace(label.QuerySelector(".theme-option-label")!.TextContent));
            Assert.NotNull(label.QuerySelector("svg[aria-hidden='true']"));
        }
        Assert.Contains("follows your device", cut.Find("label[for='theme-mode-system']").GetAttribute("title"));
    }

    [Theory]
    [InlineData("dark", TripPlanner.Contracts.Theme.ThemeMode.Dark)]
    [InlineData("system", TripPlanner.Contracts.Theme.ThemeMode.System)]
    public async Task ChoosingAnotherModeAppliesItAndSavesToTheAccount(string target, TripPlanner.Contracts.Theme.ThemeMode expected)
    {
        var client = new RecordingClient();
        Configure("light", client, signedIn: true);
        var cut = Render<ThemeSelector>();
        cut.WaitForState(() => !cut.Find(".theme-selector").ClassList.Contains("theme-selector-loading"));

        await cut.Find($"#theme-mode-{target}").ChangeAsync(Checked());

        Assert.Equal(expected, Assert.Single(client.SavedModes));
        Assert.Equal(target, State.CurrentMode.ToCssValue());
        var call = Assert.Single(JSInterop.Invocations, i => i.Identifier == ApplyTheme);
        Assert.Equal([target, "accountPreference", true], call.Arguments.Take(3));
        Assert.Contains("saved to your account", cut.Find("[aria-live='polite']").TextContent);
    }

    [Fact]
    public async Task FailedAccountSaveStillAppliesTheChoiceOnThisDeviceAndAllowsRetry()
    {
        Configure("light", new ThrowingClient(new HttpRequestException("offline")), signedIn: true);
        var cut = Render<ThemeSelector>();
        cut.WaitForState(() => !cut.Find(".theme-selector").ClassList.Contains("theme-selector-loading"));

        await cut.Find("#theme-mode-dark").ChangeAsync(Checked());

        Assert.Equal(TripPlanner.Web.Features.Theme.ThemeMode.Dark, State.CurrentMode);
        Assert.Contains("couldn't save", cut.Find("[aria-live='polite']").TextContent);
        Assert.Contains("still applied on this device", cut.Find("[aria-live='polite']").TextContent);
        Assert.All(cut.FindAll("input[type='radio']"), r => Assert.False(r.HasAttribute("disabled")));
    }

    [Fact]
    public async Task VisitorChoiceIsRememberedOnTheDeviceWithoutCallingTheApi()
    {
        var client = new RecordingClient();
        Configure("system", client, signedIn: false);
        var cut = Render<ThemeSelector>();
        cut.WaitForState(() => !cut.Find(".theme-selector").ClassList.Contains("theme-selector-loading"));

        await cut.Find("#theme-mode-light").ChangeAsync(Checked());

        Assert.Empty(client.SavedModes);
        var call = Assert.Single(JSInterop.Invocations, i => i.Identifier == ApplyTheme);
        Assert.Equal(["light", "temporaryVisitorChoice", true], call.Arguments.Take(3));
        Assert.Contains("applied on this device", cut.Find("[aria-live='polite']").TextContent);
    }

    [Fact]
    public async Task ReselectingTheCurrentModeDoesNothing()
    {
        var client = new RecordingClient();
        Configure("dark", client, signedIn: true);
        var cut = Render<ThemeSelector>();
        cut.WaitForState(() => !cut.Find(".theme-selector").ClassList.Contains("theme-selector-loading"));

        await cut.Find("#theme-mode-dark").ChangeAsync(Checked());

        Assert.Empty(client.SavedModes);
        Assert.DoesNotContain(JSInterop.Invocations, i => i.Identifier == ApplyTheme);
    }

    [Fact]
    public void SurvivesTokenChallengeWhenLoadingAccountPreference()
    {
        // A resumed circuit on a process that lost its token cache throws a challenge from the
        // preference lookup; the control must fall back to the browser mode instead of
        // tearing down the whole circuit.
        Configure("dark", new ThrowingClient(new MicrosoftIdentityWebChallengeUserException(
            new MsalUiRequiredException("invalid_grant", "interaction required"), ["api://trip-planner/access_as_user"])), signedIn: true);

        var cut = Render<ThemeSelector>();

        cut.WaitForAssertion(() => Assert.DoesNotContain("theme-selector-loading", cut.Markup, StringComparison.Ordinal));
        Assert.Equal(TripPlanner.Web.Features.Theme.ThemeMode.Dark, State.CurrentMode);
    }

    private sealed class ThrowingClient : IThemePreferenceApiClient
    {
        private readonly Exception _failure;
        public ThrowingClient(Exception failure) => _failure = failure;
        public Task<ThemePreferenceResponse?> GetAsync(CancellationToken cancellationToken = default) => Task.FromException<ThemePreferenceResponse?>(_failure);
        public Task<ThemePreferenceResponse> SaveAsync(TripPlanner.Contracts.Theme.ThemeMode mode, CancellationToken cancellationToken = default) => Task.FromException<ThemePreferenceResponse>(_failure);
    }

    private sealed class RecordingClient : IThemePreferenceApiClient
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
