using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace TripPlanner.E2E.Tests.Infrastructure;

/// <summary>
/// A throwaway trip created through the app's own trip form for the signed-in storage-state user, and deleted
/// through the app's own delete flow on dispose (also when the test fails). The shared fixture trip is never changed.
/// The app exposes no data API to a cookie-only session, so only what the trip form can hold is created here
/// (a long name and description, chosen dates); a case that needs more skips with a stated reason.
/// </summary>
public sealed partial class TripSurfaceTestData : IAsyncDisposable
{
    private readonly BrowserFixture _browsers;

    private TripSurfaceTestData(BrowserFixture browsers, Guid tripId, string name)
    {
        _browsers = browsers;
        TripId = tripId;
        Name = name;
    }

    public Guid TripId { get; }

    public string Name { get; }

    /// <summary>Creates a trip, or throws <see cref="DataUnavailableException"/> so the calling case skips.</summary>
    public static async Task<TripSurfaceTestData> CreateTripAsync(
        BrowserFixture browsers, string name, string description, DateOnly? start = null, DateOnly? end = null)
    {
        try
        {
            var (context, page) = await browsers.NewSignedInPageAsync(new ViewportScenario("data", 1280, 900));
            await using var _ = context;
            await page.GotoAsync(E2EEnvironment.Url("/trips/new"));
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            await page.Locator("#name").FillAsync(name);
            await page.Locator("#description").FillAsync(description);
            if (start is { } from)
            {
                await page.Locator("#startDate").FillAsync(from.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            }

            if (end is { } to)
            {
                await page.Locator("#endDate").FillAsync(to.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            }

            await page.Locator("form button[type='submit']").ClickAsync();
            await page.WaitForURLAsync(TripUrl(), new PageWaitForURLOptions { Timeout = 20_000 });
            var match = TripUrl().Match(page.Url);
            return new TripSurfaceTestData(browsers, Guid.Parse(match.Groups["id"].Value), name);
        }
        catch (Exception ex) when (ex is PlaywrightException or TimeoutException or FormatException)
        {
            throw new DataUnavailableException($"A throwaway trip could not be created through the trip form: {ex.Message}");
        }
    }

    private static async Task<string> FormProblemsAsync(IPage page)
    {
        var messages = await page.Locator(".validation-message, .alert-danger, .text-danger").AllTextContentsAsync();
        return $"{page.Url} {string.Join(" | ", messages.Select(m => m.Trim()).Where(m => m.Length > 0))}";
    }

    /// <summary>
    /// Adds a leg that covers the whole trip and fills it with items through the app's own entry forms: every color the
    /// item color picker offers in turn, and Location and Confirmation left empty on some rows. Throws
    /// <see cref="DataUnavailableException"/> so the calling case skips when a form cannot be completed.
    /// </summary>
    public async Task SeedBusyLegAsync(DateOnly tripStart, DateOnly tripEnd, int itemCount = 40)
    {
        var (context, page) = await _browsers.NewSignedInPageAsync(new ViewportScenario("seed", 1280, 900));
        await using var _ = context;
        try
        {
            await page.GotoAsync(E2EEnvironment.Url($"/trips/{TripId:D}/legs/new"));
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            await page.Locator("#leg-title").FillAsync("Busy leg");
            await page.Locator("label[for='leg-kind-stay']").ClickAsync();
            await page.Locator("#leg-start").FillAsync($"{tripStart:yyyy-MM-dd}T00:00");
            await page.Locator("#leg-end").FillAsync($"{tripEnd:yyyy-MM-dd}T23:30");
            await page.Locator("form button[type='submit']").ClickAsync();
            await page.WaitForURLAsync(new Regex(@"/trips/[0-9a-fA-F-]{36}(\?|#|$)"), new PageWaitForURLOptions { Timeout = 20_000 });
            await page.GotoAsync(E2EEnvironment.Url($"/trips/{TripId:D}?tab=overview"));
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            var legIds = await page.Locator("[id^='leg-']").EvaluateAllAsync<string[]>("els => els.map(e => e.id)");
            var leg = legIds.Select(id => Guid.TryParse(id["leg-".Length..], out var g) ? g : (Guid?)null).FirstOrDefault(g => g is not null)
                ?? throw new DataUnavailableException($"The seeded leg could not be found on the trip page (ids: {string.Join(", ", legIds)}).");
            var days = tripEnd.DayNumber - tripStart.DayNumber + 1;
            string[]? colors = null;
            for (var index = 0; index < itemCount; index++)
            {
                var start = tripStart.ToDateTime(TimeOnly.MinValue).AddDays(index % days).AddHours(6 + (index / days % 14));
                await page.GotoAsync(E2EEnvironment.Url($"/trips/{TripId:D}/items/new?legId={leg:D}&startLocal={start:yyyy-MM-dd'T'HH:mm:ss}"));
                await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
                await page.Locator("#item-name").FillAsync($"Seed item {index + 1}");
                await page.Locator("#item-color").ClickAsync();
                colors ??= (await page.Locator(".item-color-option[data-color]").EvaluateAllAsync<string[]>("els => els.map(e => e.dataset.color).filter(Boolean)"));
                await page.Locator($".item-color-option[data-color='{colors[index % colors.Length]}']").ClickAsync();
                if (index % 3 != 0)
                {
                    await page.Locator("#item-location").FillAsync($"{index + 1} Market Street");
                    await page.Locator("#item-confirmation-code").FillAsync($"C{index + 1:000}");
                }

                await page.Locator("form button[type='submit']").ClickAsync();
                await page.WaitForURLAsync(new Regex(@"/trips/[0-9a-fA-F-]{36}(\?|#|$)"), new PageWaitForURLOptions { Timeout = 20_000 });
            }
        }
        catch (Exception ex) when (ex is PlaywrightException or TimeoutException or FormatException or InvalidOperationException)
        {
            var problems = await FormProblemsAsync(page);
            throw new DataUnavailableException($"The busy leg could not be created through the entry forms: {ex.Message.Split('\n')[0]} [{problems}]");
        }
    }

    /// <summary>Adds one item without a leg through the item form (the "needs a leg" warning case).</summary>
    public async Task AddUnassignedItemAsync(DateOnly tripStart)
    {
        try
        {
            var (context, page) = await _browsers.NewSignedInPageAsync(new ViewportScenario("seed", 1280, 900));
            await using var _ = context;
            await page.GotoAsync(E2EEnvironment.Url($"/trips/{TripId:D}/items/new?startLocal={tripStart:yyyy-MM-dd}T09:00:00"));
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            await page.Locator("#item-name").FillAsync("Seed item without a leg");
            await page.Locator("#item-leg").SelectOptionAsync(new SelectOptionValue { Value = string.Empty });
            await page.Locator("form button[type='submit']").ClickAsync();
            await page.WaitForURLAsync(new Regex(@"/trips/[0-9a-fA-F-]{36}(\?|#|$)"), new PageWaitForURLOptions { Timeout = 20_000 });
        }
        catch (Exception ex) when (ex is PlaywrightException or TimeoutException)
        {
            throw new DataUnavailableException($"An item without a leg could not be created: {ex.Message}");
        }
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            var (context, page) = await _browsers.NewSignedInPageAsync(new ViewportScenario("cleanup", 1280, 900));
            await using var _ = context;
            await page.GotoAsync(E2EEnvironment.Url($"/trips/{TripId:D}?tab=overview"));
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            await page.Locator("[data-testid='trip-more-menu'] > button").ClickAsync();
            await page.Locator("[data-testid='trip-more-menu'] .dropdown-item.text-danger").ClickAsync();
            await page.Locator("#trip-delete-confirm").ClickAsync();
            await page.WaitForURLAsync(new Regex(@"/trips(\?|$)"), new PageWaitForURLOptions { Timeout = 20_000 });
        }
        catch (Exception ex) when (ex is PlaywrightException or TimeoutException)
        {
            // Best effort: a leftover throwaway trip is named by the test that made it and is safe to delete.
            Console.Error.WriteLine($"Could not delete the throwaway trip '{Name}' ({TripId:D}): {ex.Message}");
        }
    }

    [GeneratedRegex(@"/trips/(?<id>[0-9a-fA-F-]{36})(?!/new)", RegexOptions.None)]
    private static partial Regex TripUrlPattern();

    private static Regex TripUrl() => TripUrlPattern();
}
