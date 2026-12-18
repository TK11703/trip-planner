using TripPlanner.Contracts.Theme;
using TripPlanner.Web.Features.Theme;
using Xunit;

namespace TripPlanner.Web.Tests.Theme;

public class ThemeApplicationTests
{
    [Theory]
    [InlineData("dark", TripPlanner.Web.Features.Theme.ThemeMode.Dark)]
    [InlineData("DARK", TripPlanner.Web.Features.Theme.ThemeMode.Dark)]
    [InlineData("light", TripPlanner.Web.Features.Theme.ThemeMode.Light)]
    [InlineData("system", TripPlanner.Web.Features.Theme.ThemeMode.System)]
    [InlineData(null, TripPlanner.Web.Features.Theme.ThemeMode.System)]
    [InlineData("", TripPlanner.Web.Features.Theme.ThemeMode.System)]
    [InlineData("sepia", TripPlanner.Web.Features.Theme.ThemeMode.System)]
    public void ThemeModeNames_ParseKnownValuesAndTreatEverythingElseAsSystem(string? value, TripPlanner.Web.Features.Theme.ThemeMode expected)
    {
        Assert.Equal(expected, ThemeModeNames.FromCssValue(value));
    }

    [Theory]
    [InlineData(TripPlanner.Web.Features.Theme.ThemeMode.Light, "light", TripPlanner.Contracts.Theme.ThemeMode.Light)]
    [InlineData(TripPlanner.Web.Features.Theme.ThemeMode.Dark, "dark", TripPlanner.Contracts.Theme.ThemeMode.Dark)]
    [InlineData(TripPlanner.Web.Features.Theme.ThemeMode.System, "system", TripPlanner.Contracts.Theme.ThemeMode.System)]
    public void ThemeModeNames_RoundTripCssValueAndContractMode(TripPlanner.Web.Features.Theme.ThemeMode mode, string css, TripPlanner.Contracts.Theme.ThemeMode contract)
    {
        Assert.Equal(css, mode.ToCssValue());
        Assert.Equal(contract, mode.ToContract());
        Assert.Equal(mode, ThemeModeNames.FromContract(contract));
    }

    [Fact]
    public void ContractThemeMode_SerializesSystemAsLowercaseString()
    {
        var options = new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web);
        var json = System.Text.Json.JsonSerializer.Serialize(new UpdateThemePreferenceRequest(TripPlanner.Contracts.Theme.ThemeMode.System), options);
        Assert.Contains("\"system\"", json);
        var parsed = System.Text.Json.JsonSerializer.Deserialize<UpdateThemePreferenceRequest>("{\"themeMode\":\"system\"}", options);
        Assert.Equal(TripPlanner.Contracts.Theme.ThemeMode.System, parsed!.ThemeMode);
    }

    [Fact]
    public void AccountPreferenceSource_IsAvailableForPersistedPreferences()
    {
        var response = new ThemePreferenceResponse(TripPlanner.Contracts.Theme.ThemeMode.Dark, ThemePreferenceSource.AccountPreference, DateTimeOffset.UtcNow);
        Assert.Equal(ThemePreferenceSource.AccountPreference, response.Source);
    }
}
