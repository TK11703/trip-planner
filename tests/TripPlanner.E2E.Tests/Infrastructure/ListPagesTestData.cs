using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace TripPlanner.E2E.Tests.Infrastructure;

/// <summary>
/// Disposable favorites and trips for the list-page cases (feature 050), created through the app's own forms for the
/// signed-in storage-state user and deleted through its own delete flows on dispose (also when a test fails). Every name
/// carries one random token so cleanup deletes only what this helper made; the owner's existing favorites and the shared
/// fixture trip are never changed. The favorite form requires an address, so an empty address is covered by the harness
/// skeletons, not here, and city and country are whatever the app's lookup finds (none when it finds nothing).
/// When data cannot be created the calling case skips through <see cref="DataUnavailableException"/>.
/// </summary>
public sealed partial class ListPagesTestData : IAsyncDisposable
{
    private readonly BrowserFixture _browsers;
    private readonly List<TripSurfaceTestData> _trips = [];

    private ListPagesTestData(BrowserFixture browsers, string token)
    {
        _browsers = browsers;
        Token = token;
    }

    /// <summary>The random token every name made here contains; search for it to find only this helper's data.</summary>
    public string Token { get; }

    public sealed record CreatedFavorite(Guid Id, string Name, string Address);

    public List<CreatedFavorite> Favorites { get; } = [];

    /// <summary>A 150-character favorite name (a reader sees it wrap), an unbroken 80-character one, a web-link address, and a normal place.</summary>
    public CreatedFavorite? LongName => Favorites.FirstOrDefault(f => f.Name.Length >= 150);

    public CreatedFavorite? UnbrokenName => Favorites.FirstOrDefault(f => f.Name.EndsWith(new string('W', 80), StringComparison.Ordinal));

    public CreatedFavorite? WebLink => Favorites.FirstOrDefault(f => f.Address.StartsWith("https://", StringComparison.Ordinal));

    public CreatedFavorite? Normal => Favorites.FirstOrDefault(f => f.Name.EndsWith("Museum Island", StringComparison.Ordinal));

    public IReadOnlyList<TripSurfaceTestData> Trips => _trips;

    /// <summary>An empty helper with only its token, for cases that add trips (or nothing) and need no favorites.</summary>
    public static ListPagesTestData Create(BrowserFixture browsers) => new(browsers, $"Lp{Guid.NewGuid():N}"[..12]);

    /// <summary>Creates the favorites (the normal one must succeed; the others are kept when the app accepts them), or throws <see cref="DataUnavailableException"/>.</summary>
    public static async Task<ListPagesTestData> CreateFavoritesAsync(BrowserFixture browsers)
    {
        var data = new ListPagesTestData(browsers, $"Lp{Guid.NewGuid():N}"[..12]);
        try
        {
            var token = data.Token;
            var requests = new (string Name, string Address)[]
            {
                ($"{token} Museum Island", "Bodestrasse 1, Berlin, Germany"),
                ($"{token} {new string('l', 80)} a long favorite name that must wrap in full {new string('n', 30)}"[..150], "Bodestrasse 2, Berlin, Germany"),
                ($"{token}{new string('W', 80)}", "Bodestrasse 3, Berlin, Germany"),
                ($"{token} Saved map link", "https://maps.app.goo.gl/" + token)
            };
            var (context, page) = await browsers.NewSignedInPageAsync(new ViewportScenario("data", 1280, 900));
            await using var _ = context;
            foreach (var (name, address) in requests)
            {
                try
                {
                    await page.GotoAsync(E2EEnvironment.Url("/favorites/new?returnUrl=%2Ffavorites"));
                    await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
                    await page.Locator("#favorite-name").FillAsync(name);
                    await page.Locator("#favorite-address").FillAsync(address);
                    await page.Locator("#favorite-form button[type='submit']").ClickAsync();
                    await page.WaitForURLAsync(FavoritesListUrl(), new PageWaitForURLOptions { Timeout = 20_000 });
                    data.Favorites.Add(new CreatedFavorite(Guid.Empty, name, address));
                }
                catch (Exception ex) when (ex is PlaywrightException or TimeoutException)
                {
                    if (name.EndsWith("Museum Island", StringComparison.Ordinal))
                    {
                        throw;
                    }
                }
            }

            await page.GotoAsync(E2EEnvironment.Url($"/favorites?q={token}"));
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            var testIds = await page.Locator("[data-testid^='favorite-edit-']").EvaluateAllAsync<string[]>("els => els.map(e => e.dataset.testid + '|' + e.textContent.trim())");
            for (var index = 0; index < data.Favorites.Count; index++)
            {
                var favorite = data.Favorites[index];
                var hit = testIds.FirstOrDefault(entry => entry.EndsWith("|" + favorite.Name, StringComparison.Ordinal));
                if (hit is not null && Guid.TryParse(hit.Split('|')[0]["favorite-edit-".Length..], out var id))
                {
                    data.Favorites[index] = favorite with { Id = id };
                }
            }

            if (data.Normal is null || data.Normal.Id == Guid.Empty)
            {
                throw new DataUnavailableException("The throwaway favorites were created but could not be found in the list.");
            }

            return data;
        }
        catch (Exception ex) when (ex is PlaywrightException or TimeoutException)
        {
            await data.DisposeAsync();
            throw new DataUnavailableException($"Throwaway favorites could not be created through the favorite form: {ex.Message.Split('\n')[0]}");
        }
        catch (DataUnavailableException)
        {
            await data.DisposeAsync();
            throw;
        }
    }

    /// <summary>Adds a throwaway trip with a 150-character name and an unbroken 80-character name through the trip form.</summary>
    public async Task AddTripsWithLongNamesAsync()
    {
        _trips.Add(await TripSurfaceTestData.CreateTripAsync(
            _browsers, $"{Token} {new string('w', 80)} a long trip name that wraps {new string('m', 50)}"[..150], "A long trip name for the list-page cases."));
        _trips.Add(await TripSurfaceTestData.CreateTripAsync(
            _browsers, $"{Token}{new string('W', 80)}", "An unbroken trip name for the list-page cases."));
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var trip in _trips)
        {
            await trip.DisposeAsync();
        }

        _trips.Clear();
        if (Favorites.Count == 0)
        {
            return;
        }

        try
        {
            var (context, page) = await _browsers.NewSignedInPageAsync(new ViewportScenario("cleanup", 1280, 900));
            await using var _ = context;
            await page.GotoAsync(E2EEnvironment.Url($"/favorites?q={Token}"));
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            if (await page.Locator("#favorite-select-all").CountAsync() == 0)
            {
                return;
            }

            // Only rows matching this helper's token are listed, so select-all removes exactly what was made here.
            await page.Locator("#favorite-select-all").CheckAsync();
            await page.Locator("#favorite-delete-selected").ClickAsync();
            await page.Locator("#favorite-bulk-delete-confirm").ClickAsync();
            await page.Locator("#favorite-bulk-delete-confirm").WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached, Timeout = 20_000 });
        }
        catch (Exception ex) when (ex is PlaywrightException or TimeoutException)
        {
            // Best effort: leftovers are named with the token and are safe to delete.
            Console.Error.WriteLine($"Could not delete the throwaway favorites ('{Token}'): {ex.Message}");
        }
        finally
        {
            Favorites.Clear();
        }
    }

    [GeneratedRegex(@"/favorites(\?|$)", RegexOptions.None)]
    private static partial Regex FavoritesListUrlPattern();

    private static Regex FavoritesListUrl() => FavoritesListUrlPattern();
}
