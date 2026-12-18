using Bunit;
using Microsoft.Extensions.DependencyInjection;
using TripPlanner.Contracts.Theme;
using TripPlanner.Web.Features.Theme;

namespace TripPlanner.Web.Tests.Navigation;

internal static class ThemeTestExtensions
{
    /// <summary>Registers what the topbar theme control needs, with no account preference saved.</summary>
    public static void AddThemeServices(this BunitContext context)
    {
        context.Services.AddScoped<ThemeStateService>();
        context.Services.AddSingleton<IThemePreferenceApiClient>(new NoAccountPreferenceClient());
        context.Services.AddScoped<AccountThemeInitializer>();
    }

    private sealed class NoAccountPreferenceClient : IThemePreferenceApiClient
    {
        public Task<ThemePreferenceResponse?> GetAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<ThemePreferenceResponse?>(null);

        public Task<ThemePreferenceResponse> SaveAsync(TripPlanner.Contracts.Theme.ThemeMode mode, CancellationToken cancellationToken = default)
            => Task.FromResult(new ThemePreferenceResponse(mode, ThemePreferenceSource.AccountPreference, DateTimeOffset.UtcNow));
    }
}
