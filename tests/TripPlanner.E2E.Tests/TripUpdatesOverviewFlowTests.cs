using Microsoft.Playwright;
using TripPlanner.E2E.Tests.Infrastructure;

namespace TripPlanner.E2E.Tests;

public sealed class TripUpdatesOverviewFlowTests
{
    private const string StorageStateVariable = "TRIPPLANNER_E2E_STORAGESTATE";
    private const string TripIdVariable = "TRIPPLANNER_E2E_TRIP_ID";

    [AppUnderTestFact]
    public async Task OverviewMeasuresRightColumnScrollableFeedAndDistinctThemeTreatments()
    {
        var storageState = Environment.GetEnvironmentVariable(StorageStateVariable);
        var tripId = Environment.GetEnvironmentVariable(TripIdVariable);
        if (string.IsNullOrWhiteSpace(storageState) || !File.Exists(storageState))
        {
            throw new InvalidOperationException(
                $"Set {StorageStateVariable} to an isolated authenticated Playwright storage-state file.");
        }
        if (!Guid.TryParse(tripId, out var parsedTripId))
        {
            throw new InvalidOperationException(
                $"Set {TripIdVariable} to an isolated trip id pre-seeded with at least 30 trip updates.");
        }

        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new() { Headless = true });
        await using var context = await browser.NewContextAsync(new()
        {
            IgnoreHTTPSErrors = true,
            StorageStatePath = storageState,
            ViewportSize = new ViewportSize { Width = 1440, Height = 900 }
        });
        var page = await context.NewPageAsync();
        await page.GotoAsync(E2EEnvironment.Url($"/trips/{parsedTripId:D}?tab=overview"));
        await Assertions.Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Latest Trip Updates" })).ToBeVisibleAsync();
        await page.WaitForFunctionAsync("() => document.querySelectorAll('.trip-update-entry').length >= 30",
            null, new() { Timeout = 10_000 });
        Assert.Equal(0, await page.Locator("[aria-label='Trip dashboard']").CountAsync());
        Assert.Equal(0, await page.GetByText("Estimated total", new() { Exact = true }).CountAsync());
        Assert.Equal(0, await page.GetByText("There's more to explore", new() { Exact = true }).CountAsync());
        var placement = await page.EvaluateAsync<bool>("""
            () => {
                const updates = document.querySelector('.trip-updates-card');
                const sharing = [...document.querySelectorAll('.trip-overview h2')]
                    .find(heading => heading.textContent.trim() === 'Sharing');
                return !!updates && !!sharing
                    && updates.closest('.col-lg-4') === sharing.closest('.col-lg-4')
                    && !!(updates.compareDocumentPosition(sharing) & Node.DOCUMENT_POSITION_FOLLOWING);
            }
            """);
        Assert.True(placement, "Latest Trip Updates must be above Sharing in the right column.");
        var localTimeZone = await page.EvaluateAsync<string>(
            "() => Intl.DateTimeFormat().resolvedOptions().timeZone");
        await page.WaitForFunctionAsync(
            "({ zone, offset }) => { const time = document.querySelector('time[data-localize]'); return !!time && time.title.includes(zone) && time.title.includes(offset) && /^(Just now|\\d+ (minute|hour|day|month|year)s? ago)$/.test(time.textContent); }",
            new
            {
                zone = localTimeZone,
                offset = await page.EvaluateAsync<string>("() => { const instant = new Date(document.querySelector('time[data-localize]').dateTime); return new Intl.DateTimeFormat(undefined, { timeZoneName: 'shortOffset' }).formatToParts(instant).find(part => part.type === 'timeZoneName').value; }")
            }, new() { Timeout = 5_000 });

        var refreshAction = page.GetByRole(AriaRole.Button, new() { Name = "Refresh trip updates", Exact = true });
        await Assertions.Expect(refreshAction).ToHaveAttributeAsync("title", "Refresh trip updates");
        Assert.Equal(string.Empty, (await refreshAction.InnerTextAsync()).Trim());
        var noteDraft = page.Locator(".trip-note-composer textarea");
        await noteDraft.FillAsync("Unsaved note retained across collapse.");
        var collapse = page.GetByRole(AriaRole.Button, new() { Name = "Collapse trip updates", Exact = true });
        await Assertions.Expect(collapse).ToHaveAttributeAsync("aria-expanded", "true");
        await collapse.FocusAsync();
        await page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(page.Locator(".trip-updates-body")).ToBeHiddenAsync();
        // Checked before the draft is edited: filling the textarea moves focus to it.
        await Assertions.Expect(page.GetByRole(AriaRole.Button, new() { Name = "Expand trip updates", Exact = true })).ToBeFocusedAsync();
        await Assertions.Expect(page.Locator("footer.trip-updates-footer")).ToBeVisibleAsync();
        await Assertions.Expect(noteDraft).ToBeVisibleAsync();
        await noteDraft.FillAsync("Edited while the feed is collapsed.");
        Assert.True(await page.EvaluateAsync<bool>("""
            () => {
                const card = document.querySelector('.trip-updates-card');
                const header = card.querySelector('.trip-updates-card-header');
                const footer = card.querySelector('footer.trip-updates-footer');
                const controls = header.querySelectorAll('button');
                return Math.abs(card.getBoundingClientRect().height
                        - header.getBoundingClientRect().height - footer.getBoundingClientRect().height - 2) <= 1
                    && !footer.closest('.trip-updates-body')
                    && controls[controls.length - 1].getAttribute('aria-label') === 'Expand trip updates';
            }
            """));
        var expand = page.GetByRole(AriaRole.Button, new() { Name = "Expand trip updates", Exact = true });
        await Assertions.Expect(expand).ToHaveAttributeAsync("aria-expanded", "false");
        await expand.FocusAsync();
        await page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(page.Locator(".trip-updates-body")).ToBeVisibleAsync();
        await Assertions.Expect(noteDraft).ToHaveValueAsync("Edited while the feed is collapsed.");
        await noteDraft.FillAsync(string.Empty);

        foreach (var width in new[] { 360, 768, 1440 })
        {
            await page.SetViewportSizeAsync(width, 900);
            await page.WaitForTimeoutAsync(100);
            var geometry = await page.EvaluateAsync<FeedGeometry>("""
                () => {
                    const card = document.querySelector('.trip-updates-card');
                    const parent = card?.parentElement;
                    const list = card?.querySelector('.trip-updates-list-region');
                    const composer = card?.querySelector('.trip-note-composer');
                    const cardBox = card?.getBoundingClientRect();
                    const parentBox = parent?.getBoundingClientRect();
                    const composerTop = composer?.getBoundingClientRect().top;
                    if (list) list.scrollTop = list.scrollHeight;
                    const scrolledComposerTop = composer?.getBoundingClientRect().top;
                    return {
                        widthDifference: Math.abs((cardBox?.width ?? 0) - (parentBox?.width ?? 0)
                            + parseFloat(getComputedStyle(parent).paddingLeft) + parseFloat(getComputedStyle(parent).paddingRight)),
                        documentOverflow: document.documentElement.scrollWidth > window.innerWidth,
                        listOverflows: !!list && list.scrollHeight > list.clientHeight,
                        composerOutsideList: !!composer && !composer.closest('.trip-updates-list-region'),
                        composerStaysVisible: !!composer && Math.abs((composerTop ?? 0) - (scrolledComposerTop ?? 0)) <= 1,
                        listCanScroll: !!list && list.scrollTop > 0
                    };
                }
                """);
            Assert.True(geometry.WidthDifference <= 1, $"Card width diverged at {width}px by {geometry.WidthDifference}px.");
            Assert.False(geometry.DocumentOverflow, $"Document has horizontal overflow at {width}px.");
            Assert.True(geometry.ListOverflows, $"The list did not scroll at {width}px.");
            Assert.True(geometry.ComposerOutsideList);
            Assert.True(geometry.ComposerStaysVisible);
            Assert.True(geometry.ListCanScroll);
            Assert.True(await page.EvaluateAsync<bool>("""
                () => {
                    const entries = [...document.querySelectorAll('.trip-update-entry')];
                    return entries.every((entry, index) => {
                        const connector = getComputedStyle(entry, '::before');
                        const content = entry.querySelector('.trip-update-content');
                        const contentStyle = getComputedStyle(content);
                        const icon = entry.querySelector('.trip-update-icon').getBoundingClientRect();
                        if (parseFloat(getComputedStyle(entry).borderBottomWidth) !== 0
                            || content.getBoundingClientRect().left <= icon.right) return false;
                        if (index === entries.length - 1) {
                            return connector.content === 'none' && parseFloat(contentStyle.borderBlockEndWidth) === 0;
                        }
                        const entryBox = entry.getBoundingClientRect();
                        const nextIcon = entries[index + 1].querySelector('.trip-update-icon').getBoundingClientRect();
                        const lineStart = entryBox.top + parseFloat(connector.insetBlockStart);
                        const lineCenter = entryBox.left + parseFloat(connector.insetInlineStart)
                            + parseFloat(connector.borderInlineStartWidth) / 2;
                        return connector.borderInlineStartStyle === 'dotted'
                            && contentStyle.borderBlockEndStyle === 'dotted'
                            && Math.abs(lineCenter - (icon.left + icon.width / 2)) <= 1
                            && Math.abs(lineStart - icon.bottom) <= 1
                            && Math.abs(lineStart + parseFloat(connector.height) - nextIcon.top) <= 1;
                    });
                }
                """), $"Dotted connectors or content-only separators were misaligned at {width}px.");
        }

        var labels = await page.Locator(".trip-update-category").AllTextContentsAsync();
        Assert.Contains("Audit", labels);
        Assert.Contains("Leg", labels);
        Assert.Contains("Item", labels);
        Assert.Contains("Share", labels);
        Assert.Contains("Note", labels);
        Assert.True(await page.EvaluateAsync<bool>("""
            () => [...document.querySelectorAll('.trip-update-entry')].every(entry =>
                !!entry.querySelector('.trip-update-content h3')
                && !!entry.querySelector('.trip-update-category')
                && !!(entry.querySelector('.trip-update-content h3').compareDocumentPosition(
                    entry.querySelector('.trip-update-category')) & Node.DOCUMENT_POSITION_FOLLOWING))
            """));

        foreach (var theme in new[] { "light", "dark" })
        {
            await page.EvaluateAsync("theme => window.tripPlannerTheme.applyTheme(theme)", theme);
            var colors = await page.EvaluateAsync<string[]>("""
                () => [...document.querySelectorAll('.trip-update-icon')].map(element => getComputedStyle(element).backgroundColor)
                    .filter(color => color !== 'rgba(0, 0, 0, 0)')
                """);
            Assert.True(colors.Distinct(StringComparer.Ordinal).Count() >= 5, $"Category colors were not distinct in {theme} theme.");
        }

        var cardWidthBeforeSidebarToggle = await page.Locator(".trip-updates-card").EvaluateAsync<double>(
            "element => element.getBoundingClientRect().width");
        var collapseNavigation = page.GetByRole(AriaRole.Button, new() { Name = "Collapse navigation" });
        await collapseNavigation.ClickAsync();
        await Assertions.Expect(page.GetByRole(AriaRole.Button, new() { Name = "Expand navigation" })).ToHaveAttributeAsync(
            "aria-expanded", "false");
        await page.WaitForFunctionAsync(
            "(previousWidth) => document.querySelector('.trip-updates-card').getBoundingClientRect().width > previousWidth",
            cardWidthBeforeSidebarToggle, new() { Timeout = 5_000 });
        await page.GetByRole(AriaRole.Button, new() { Name = "Expand navigation" }).ClickAsync();

        var refresh = page.GetByRole(AriaRole.Button, new() { Name = "Refresh trip updates", Exact = true });
        await refresh.FocusAsync();
        await page.Keyboard.PressAsync("Tab");
        Assert.NotEqual("BODY", await page.EvaluateAsync<string>("() => document.activeElement?.tagName ?? 'BODY'"));

        var details = page.GetByRole(AriaRole.Link, new() { Name = "Itinerary" });
        Assert.True(await details.IsVisibleAsync());
        await details.ClickAsync();
        await page.WaitForURLAsync(url => url.Contains("tab=details", StringComparison.OrdinalIgnoreCase));
        var map = page.GetByRole(AriaRole.Link, new() { Name = "Map" });
        Assert.True(await map.IsVisibleAsync());
        await map.ClickAsync();
        await page.WaitForURLAsync(url => url.Contains("tab=map", StringComparison.OrdinalIgnoreCase));
    }

    // A class with setters: Playwright cannot construct a positional record from script results.
    private sealed class FeedGeometry
    {
        public double WidthDifference { get; set; }
        public bool DocumentOverflow { get; set; }
        public bool ListOverflows { get; set; }
        public bool ComposerOutsideList { get; set; }
        public bool ComposerStaysVisible { get; set; }
        public bool ListCanScroll { get; set; }
    }
}
