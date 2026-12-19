using Microsoft.Playwright;
using TripPlanner.E2E.Tests.Infrastructure;
using Xunit;

namespace TripPlanner.E2E.Tests;

/// <summary>
/// Feature 044: the Inbox groups drafts by readiness. These run against a signed-in account whose Inbox holds drafts in
/// all three groups (Ready to add, Needs a choice, Needs details); see <see cref="E2EEnvironment.SignedInSkipReason"/>.
/// </summary>
[Trait("Category", "E2E")]
[Collection(BrowserFixture.CollectionName)]
public sealed class InboxReviewFlowTests(BrowserFixture browsers)
{
    private static readonly ViewportScenario Smallest = new("smallest", 320, 700);

    private async Task<(IBrowserContext Context, IPage Page)> OpenInboxAsync(ViewportScenario viewport, string theme = "light")
    {
        var (context, page) = await browsers.NewSignedInPageAsync(viewport);
        await context.AddCookiesAsync([new Cookie { Name = "tp-theme", Value = theme, Url = E2EEnvironment.BaseUrl! }]);
        await page.EmulateMediaAsync(new PageEmulateMediaOptions { ColorScheme = theme == "dark" ? ColorScheme.Dark : ColorScheme.Light });
        await page.GotoAsync(E2EEnvironment.Url("/inbox/drafts"));
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await Assertions.Expect(page.Locator(".draft-review-card").First).ToBeVisibleAsync();
        return (context, page);
    }

    [SignedInAppUnderTestFact]
    public async Task OnTheSmallestPhone_CardsStackWithoutOverflow_AndEveryActionIsAtLeast44High()
    {
        var (context, page) = await OpenInboxAsync(Smallest);
        await using var _ = context;

        var overflows = await page.EvaluateAsync<bool>("() => document.documentElement.scrollWidth > document.documentElement.clientWidth");
        var shortest = await page.EvaluateAsync<double>("() => Math.min(...[...document.querySelectorAll('.draft-review-actions .btn')].map(b => b.getBoundingClientRect().height))");

        Assert.False(overflows, "The Inbox scrolls sideways at 320px.");
        Assert.True(shortest >= 44, $"An action is {shortest}px high.");
    }

    [SignedInAppUnderTestFact]
    public async Task ReadyDrafts_ShowTheBulkButton_AndTheSummaryListsWhereEachGoes()
    {
        var (context, page) = await OpenInboxAsync(ViewportScenario.Desktop);
        await using var _ = context;

        await page.Locator("[data-testid='draft-bulk-add']").ClickAsync();

        var summary = page.Locator("dialog[data-testid='draft-bulk-summary']");
        await Assertions.Expect(summary).ToBeVisibleAsync();
        await Assertions.Expect(summary.Locator("li").First).ToContainTextAsync(" to ");

        // Cancelling must leave every draft where it was.
        var before = await page.Locator(".draft-review-card").CountAsync();
        await page.Locator("#draft-bulk-cancel").ClickAsync();
        await Assertions.Expect(summary).ToBeHiddenAsync();
        Assert.Equal(before, await page.Locator(".draft-review-card").CountAsync());
    }

    [SignedInAppUnderTestFact]
    public async Task Discard_AsksFirst()
    {
        var (context, page) = await OpenInboxAsync(ViewportScenario.Desktop);
        await using var _ = context;
        var before = await page.Locator(".draft-review-card").CountAsync();

        await page.Locator(".draft-review-actions .btn-outline-danger").First.ClickAsync();
        await Assertions.Expect(page.Locator("dialog[data-testid='draft-discard-confirm']")).ToBeVisibleAsync();
        await page.Locator("#draft-discard-cancel").ClickAsync();

        Assert.Equal(before, await page.Locator(".draft-review-card").CountAsync());
    }

    [SignedInAppUnderTestTheory]
    [InlineData("light", 1280)]
    [InlineData("dark", 1280)]
    [InlineData("light", 360)]
    [InlineData("dark", 360)]
    public async Task Inbox_HasNoSeriousOrCriticalViolations(string theme, int width)
    {
        var (context, page) = await OpenInboxAsync(new ViewportScenario("scan", width, 900), theme);
        await using var _ = context;

        var violations = await AccessibilityScanner.ScanPageAsync(page, $"Inbox [{theme}, {width}px]");

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }
}
