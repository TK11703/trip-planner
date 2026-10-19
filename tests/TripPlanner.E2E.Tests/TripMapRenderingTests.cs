using System.Collections.Concurrent;
using Microsoft.Playwright;
using TripPlanner.E2E.Tests.Infrastructure;

namespace TripPlanner.E2E.Tests;

public sealed class TripMapRenderingTests
{
    [AppUnderTestFact]
    public async Task LeafletStylesSurviveBlazorEnhancedNavigation()
    {
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new() { Headless = true });
        var page = await browser.NewPageAsync(new() { IgnoreHTTPSErrors = true });
        await page.RouteAsync("https://*.tile.openstreetmap.org/**", route => route.AbortAsync());
        await page.GotoAsync(E2EEnvironment.Url("/"));
        await page.WaitForFunctionAsync("() => !!window.Blazor");
        await page.EvaluateAsync("""
            async () => {
                window.navigationSentinel = true;
                const element = document.createElement('div');
                element.style.cssText = 'height: 480px; width: 800px';
                document.body.appendChild(element);
                window.mapModule = await import('/js/tripMap.js');
                await window.mapModule.init(element, [{ title: 'Paris', latitude: 48.86, longitude: 2.34 }]);
            }
            """);
        await Assertions.Expect(page.Locator("link[data-leaflet]")).ToHaveCountAsync(1);

        await page.GetByRole(AriaRole.Navigation, new() { Name = "Primary navigation" })
            .GetByRole(AriaRole.Link, new() { Name = "FAQ", Exact = true }).ClickAsync();
        await Assertions.Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Frequently asked questions" }))
            .ToBeVisibleAsync();

        Assert.True(await page.EvaluateAsync<bool>("() => window.navigationSentinel === true"));
        await Assertions.Expect(page.Locator("link[data-leaflet]")).ToHaveCountAsync(1);
        Assert.True(await page.EvaluateAsync<bool>("() => !!document.querySelector('link[data-leaflet]')?.sheet"));
        await page.EvaluateAsync("""
            async () => {
                const element = document.createElement('div');
                element.id = 'map-after-navigation';
                element.style.cssText = 'height: 480px; width: 800px';
                document.body.appendChild(element);
                await window.mapModule.init(element, [{ title: 'Paris', latitude: 48.86, longitude: 2.34 }]);
            }
            """);
        await Assertions.Expect(page.Locator("#map-after-navigation")).ToHaveCSSAsync("overflow", "hidden");
        await Assertions.Expect(page.Locator("#map-after-navigation .leaflet-tile").First)
            .ToHaveCSSAsync("position", "absolute");
    }

    [AppUnderTestFact]
    public async Task MapWaitsForStylesAndRetainsCanvasAcrossVisibilityChanges()
    {
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new() { Headless = true });
        var page = await browser.NewPageAsync();
        var errors = new ConcurrentQueue<string>();
        page.PageError += (_, error) => errors.Enqueue(error);
        var releaseStyles = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await page.RouteAsync("**/*", async route =>
        {
            var path = new Uri(route.Request.Url).AbsolutePath;
            if (path == "/")
            {
                await route.FulfillAsync(new()
                {
                    ContentType = "text/html",
                    Body = """
                        <div id="map" style="height: 480px; width: 800px"></div>
                        <script type="module">
                        window.mapModule = await import('/js/tripMap.js');
                        window.points = [{ title: 'Paris', latitude: 48.86, longitude: 2.34 }];
                        window.mapReady = window.mapModule.init(document.querySelector('#map'), window.points);
                        </script>
                        """
                });
            }
            else if (path is "/js/tripMap.js" or "/lib/leaflet/leaflet.js" or "/lib/leaflet/leaflet.css")
            {
                if (path.EndsWith(".css", StringComparison.Ordinal))
                {
                    await releaseStyles.Task;
                }
                await route.FulfillAsync(new()
                {
                    ContentType = path.EndsWith(".css", StringComparison.Ordinal) ? "text/css" : "text/javascript",
                    Path = Path.Combine(AppContext.BaseDirectory, "MapAssets", Path.GetFileName(path))
                });
            }
            else
            {
                await route.AbortAsync();
            }
        });

        try
        {
            await page.GotoAsync("http://trip-map.test/", new() { WaitUntil = WaitUntilState.DOMContentLoaded });
            await page.WaitForFunctionAsync("() => !!window.L");
            await page.EvaluateAsync("""
                () => {
                    window.createdMaps = [];
                    window.L.Map.addInitHook(function () { window.createdMaps.push(this); });
                }
                """);
            Assert.Equal(0, await page.Locator("#map.leaflet-container").CountAsync());
        }
        finally
        {
            releaseStyles.TrySetResult();
        }

        var handle = await page.EvaluateAsync<string>("() => window.mapReady");
        await Assertions.Expect(page.Locator("#map")).ToHaveCSSAsync("overflow", "hidden");
        await Assertions.Expect(page.Locator(".leaflet-tile").First).ToHaveCSSAsync("position", "absolute");
        await Assertions.Expect(page.Locator(".leaflet-marker-icon")).ToHaveCountAsync(1);
        var canvasId = await page.EvaluateAsync<int>("() => document.querySelector('#map')._leaflet_id");

        for (var attempt = 0; attempt < 10; attempt++)
        {
            await page.EvaluateAsync("() => { document.querySelector('#map').hidden = true; }");
            await Assertions.Expect(page.Locator("#map")).ToBeHiddenAsync();
            var width = attempt % 2 == 0 ? 360 : 800;
            await page.EvaluateAsync("""
                async width => {
                    await new Promise(requestAnimationFrame);
                    const element = document.querySelector('#map');
                    element.style.width = `${width}px`;
                    element.hidden = false;
                }
                """, width);

            await page.WaitForFunctionAsync("width => window.createdMaps[0].getSize().x === width", width);
            await Assertions.Expect(page.Locator("#map")).ToBeVisibleAsync();
            await Assertions.Expect(page.Locator("#map")).ToHaveCSSAsync("overflow", "hidden");
            await Assertions.Expect(page.Locator(".leaflet-tile").First).ToHaveCSSAsync("position", "absolute");
            Assert.Equal(canvasId, await page.EvaluateAsync<int>("() => document.querySelector('#map')._leaflet_id"));
            Assert.Equal(handle, await page.EvaluateAsync<string>("() => window.mapReady"));
            Assert.Equal(1, await page.EvaluateAsync<int>("() => window.createdMaps.length"));
            await Assertions.Expect(page.Locator(".leaflet-marker-icon")).ToHaveCountAsync(1);
        }

        await page.EvaluateAsync("""
            async () => {
                window.mapModule.dispose(await window.mapReady);
                window.mapReady = window.mapModule.init(document.querySelector('#map'), window.points);
                await window.mapReady;
            }
            """);
        Assert.NotEqual(handle, await page.EvaluateAsync<string>("() => window.mapReady"));
        await Assertions.Expect(page.Locator(".leaflet-marker-icon")).ToHaveCountAsync(1);
        await Assertions.Expect(page.Locator(".leaflet-tile").First).ToHaveCSSAsync("position", "absolute");
        Assert.Equal(2, await page.EvaluateAsync<int>("() => window.createdMaps.length"));
        await page.EvaluateAsync("""
            async () => {
                window.mapModule.dispose(await window.mapReady);
                document.querySelector('#map').style.width = '400px';
                await new Promise(requestAnimationFrame);
                await new Promise(requestAnimationFrame);
            }
            """);
        Assert.Empty(errors);
    }
}
