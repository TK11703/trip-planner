using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using TripPlanner.Contracts.EmailIngestion;
using TripPlanner.Contracts.Errors;
using TripPlanner.Web.Components.Pages.EmailIngestion;
using TripPlanner.Web.Features.EmailIngestion;
using TripPlanner.Web.Features.Feedback;
using TripPlanner.Web.Features.Profile;
using TripPlanner.Web.Tests.Infrastructure;
using TripPlanner.Web.Tests.Profile;
using Xunit;

namespace TripPlanner.Web.Tests.EmailIngestion;

/// <summary>Readiness groups, labeled actions, results, and the bulk "Add n ready items" flow on the Inbox page.</summary>
public class InboxBulkConfirmTests : BunitContext
{
    private readonly Guid _tripId = Guid.NewGuid();

    public InboxBulkConfirmTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<IProfileApiClient>(new RecordingProfileApiClient(ProfileTestData.CompleteProfile()));
        Services.AddSingleton<IFeedbackService, FeedbackService>();
        Services.AddScoped<IDraftConfirmationService, DraftConfirmationService>();
    }

    private IFeedbackService Notices => Services.GetRequiredService<IFeedbackService>();

    private PlacementCandidate Candidate(string leg, int day) =>
        new(_tripId, "West Coast", Guid.NewGuid(), leg,
            new DateTimeOffset(2026, 8, day, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(2026, 8, day + 4, 0, 0, 0, TimeSpan.Zero));

    private ParsedItemDraftDto Draft(string title, DateTime? start, DraftPlacement? placement = null, Guid? tripId = null) =>
        new(Guid.NewGuid(), Guid.NewGuid(), tripId, null, "flight", title, "SEA",
            start, "America/Los_Angeles", null, null, "ABC123", null, 0.92,
            ReviewStatus.PendingReview, DateTimeOffset.UtcNow, placement);

    private ParsedItemDraftDto Ready(string title, int day, string leg = "San Francisco")
    {
        var candidate = Candidate(leg, 10);
        return Draft(title, new DateTime(2026, 8, day, 15, 0, 0),
            new DraftPlacement(DraftPlacementStatus.Matched, _tripId, candidate.TripLegId, [candidate], "West Coast"));
    }

    private ParsedItemDraftDto Waiting(string title, int day) =>
        Draft(title, new DateTime(2026, 8, day, 15, 0, 0), new DraftPlacement(DraftPlacementStatus.NoLegCovers, _tripId, null, [], "West Coast"), _tripId);

    private IRenderedComponent<InboxDrafts> RenderInbox(StubEmailIngestionApiClient api)
    {
        Services.AddSingleton<IEmailIngestionApiClient>(api);
        var cut = Render<InboxDrafts>();
        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll("[role='status']").Where(e => e.TextContent == "Loading drafts...")));
        return cut;
    }

    private static string Text(IRenderedComponent<InboxDrafts> cut, string testId) => cut.Find($"[data-testid='{testId}']").TextContent;

    // ---- Groups ----

    [Fact]
    public void FiveDrafts_RenderThreeGroupsWithCountsAndAStatusSentenceEach()
    {
        var first = Candidate("Napa", 12);
        var second = Candidate("San Francisco", 12);
        var drafts = new[]
        {
            Ready("Flight 1", 14),
            Ready("Hotel 2", 15),
            Draft("Choose me", new DateTime(2026, 8, 16, 9, 0, 0), new DraftPlacement(DraftPlacementStatus.Ambiguous, null, null, [first, second])),
            Draft("No date", null),
            Draft("Elsewhere", new DateTime(2027, 4, 2, 9, 0, 0), new DraftPlacement(DraftPlacementStatus.OutsideTripDates, null, null, []))
        };

        var cut = RenderInbox(new StubEmailIngestionApiClient(drafts));

        Assert.Equal("2", cut.Find("[data-testid='draft-group-ready'] h2 .badge").TextContent);
        Assert.Equal("1", cut.Find("[data-testid='draft-group-choice'] h2 .badge").TextContent);
        Assert.Equal("2", cut.Find("[data-testid='draft-group-details'] h2 .badge").TextContent);
        Assert.Equal(["Ready to add", "Needs a choice", "Needs details"],
            cut.FindAll(".draft-group h2").Select(h => h.ChildNodes[0].TextContent.Trim()));
        Assert.Equal(5, cut.FindAll(".draft-review-status").Count);
        Assert.All(cut.FindAll(".draft-review-status"), status => Assert.False(string.IsNullOrWhiteSpace(status.TextContent)));
        Assert.Contains("Goes on West Coast, San Francisco", Text(cut, "draft-group-ready"), StringComparison.Ordinal);
        Assert.Contains("Choose where this belongs", Text(cut, "draft-group-choice"), StringComparison.Ordinal);
        Assert.Contains("Add a start date and time zone", Text(cut, "draft-group-details"), StringComparison.Ordinal);
        Assert.Contains("Dates fall outside your trips", Text(cut, "draft-group-details"), StringComparison.Ordinal);
    }

    [Fact]
    public void EmptyGroups_AreNotRendered_AndTheEmptyStateLinksToHistory()
    {
        var cut = RenderInbox(new StubEmailIngestionApiClient([]));

        Assert.Empty(cut.FindAll(".draft-group"));
        Assert.Equal("/inbox/history", cut.Find(".alert-info a").GetAttribute("href"));
        Assert.Contains("Forward a booking confirmation email", cut.Find(".alert-info").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void WithinAGroup_TheSoonestStartComesFirst()
    {
        var cut = RenderInbox(new StubEmailIngestionApiClient([Ready("Later", 20), Ready("Sooner", 13)]));

        Assert.Equal(["Sooner", "Later"], cut.FindAll("[data-testid='draft-group-ready'] li h3").Select(h => h.TextContent.Trim()));
    }

    [Fact]
    public void ACardShowsDatesInTheSharedFormat_WithoutEmoji()
    {
        var cut = RenderInbox(new StubEmailIngestionApiClient([Ready("Flight 1", 14)]));

        var card = cut.Find(".draft-review-card").TextContent;
        Assert.Contains("Aug 14, 2026, 3:00 PM", card, StringComparison.Ordinal);
        Assert.DoesNotContain("08/14/2026", card, StringComparison.Ordinal);
        Assert.NotNull(cut.Find(".draft-review-card svg"));
    }

    // ---- One draft ----

    [Fact]
    public void ADraftThatCannotBeAddedYet_DisablesTheButton_AndPointsAtItsReason()
    {
        var draft = Draft("No date", null);
        var cut = RenderInbox(new StubEmailIngestionApiClient([draft]));

        var add = cut.Find(".draft-review-actions .btn-primary");

        Assert.True(add.HasAttribute("disabled"));
        var reason = cut.Find($"#{add.GetAttribute("aria-describedby")}");
        Assert.Equal("Add a start date and time zone", reason.TextContent.Trim());
    }

    [Fact]
    public void AddingOneDraft_RaisesANoticeNamingTheTrip_WithAViewTripAction()
    {
        var draft = Ready("Flight 1", 14);
        var api = new StubEmailIngestionApiClient([draft]);
        var cut = RenderInbox(api);

        cut.Find(".draft-review-actions .btn-primary").Click();

        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll(".draft-review-card")));
        var notice = Assert.Single(Notices.Notices);
        Assert.Equal("Added to West Coast", notice.Message);
        Assert.Equal("View trip", notice.Action!.Label);
        notice.Action.Invoke();
        Assert.EndsWith($"/trips/{_tripId:D}", Services.GetRequiredService<NavigationManager>().Uri, StringComparison.Ordinal);
    }

    // ---- Bulk ----

    [Fact]
    public void TheBulkButton_NeedsAtLeastTwoReadyDrafts()
    {
        var one = RenderInbox(new StubEmailIngestionApiClient([Ready("Flight 1", 14)]));
        Assert.Empty(one.FindAll("[data-testid='draft-bulk-add']"));
    }

    [Fact]
    public void TheBulkButton_CountsReadyDrafts_AndLeavesOutTheOnesThatWaitInUnassigned()
    {
        var cut = RenderInbox(new StubEmailIngestionApiClient([Ready("Flight 1", 14), Ready("Hotel 2", 15), Waiting("Loose end", 16)]));

        Assert.Equal("Add 2 ready items", cut.Find("[data-testid='draft-bulk-add']").TextContent.Trim());
        Assert.Equal("3", cut.Find("[data-testid='draft-group-ready'] h2 .badge").TextContent);
    }

    [Fact]
    public void TheSummaryListsEachItemAndWhereItGoes_AndCancelSendsNothing()
    {
        var api = new StubEmailIngestionApiClient([Ready("Flight 1", 14), Ready("Hotel 2", 15)]);
        var cut = RenderInbox(api);

        cut.Find("[data-testid='draft-bulk-add']").Click();

        var summary = cut.Find("dialog[data-testid='draft-bulk-summary']");
        Assert.Equal("Add 2 items?", summary.QuerySelector(".modal-title")!.TextContent);
        Assert.Equal(["Flight 1 to West Coast, San Francisco", "Hotel 2 to West Coast, San Francisco"],
            summary.QuerySelectorAll("li").Select(li => li.TextContent.Trim()));
        Assert.Equal("Add 2 items", cut.Find("#draft-bulk-confirm").TextContent.Trim());

        cut.Find("#draft-bulk-cancel").Click();

        Assert.Empty(cut.FindAll("dialog[data-testid='draft-bulk-summary']"));
        Assert.Empty(api.Confirmed);
        Assert.Empty(Notices.Notices);
    }

    [Fact]
    public void ConfirmingTheSummary_AddsEveryReadyDraftOneAtATime_AndReportsTheResult()
    {
        var drafts = new[] { Ready("Flight 1", 14), Ready("Hotel 2", 15), Ready("Car 3", 16) };
        var api = new StubEmailIngestionApiClient(drafts);
        var cut = RenderInbox(api);

        cut.Find("[data-testid='draft-bulk-add']").Click();
        cut.Find("#draft-bulk-confirm").Click();

        cut.WaitForAssertion(() => Assert.Equal(3, api.Confirmed.Count));
        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll(".draft-review-card")));
        Assert.Equal(drafts.OrderBy(d => d.StartLocal).Select(d => d.ParsedItemDraftId), api.Confirmed);
        Assert.Empty(cut.FindAll("dialog"));
        var notice = Assert.Single(Notices.Notices);
        Assert.Equal(FeedbackKind.Success, notice.Kind);
        Assert.Equal("3 items added", notice.Message);
        Assert.Equal("View trips", notice.Action!.Label);
    }

    [Fact]
    public void AFailedDraft_KeepsItsReason_WhileTheOthersAreAddedAndReported()
    {
        var drafts = new[] { Ready("Flight 1", 14), Ready("Hotel 2", 15), Ready("Car 3", 16) };
        var api = new StubEmailIngestionApiClient(drafts) { NextError = ApiError.ValidationFailed("Start must fall within the trip leg.", "startLocal") };
        var cut = RenderInbox(api);

        cut.Find("[data-testid='draft-bulk-add']").Click();
        cut.Find("#draft-bulk-confirm").Click();

        cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".draft-review-card")));
        var remaining = cut.Find(".draft-review-card");
        Assert.Contains("Flight 1", remaining.TextContent, StringComparison.Ordinal);
        Assert.Contains("Start: Start must fall within the trip leg.", remaining.QuerySelector("[data-draft-error]")!.TextContent, StringComparison.Ordinal);
        Assert.Equal(["2 items added", "1 item could not be added"], Notices.Notices.Select(n => n.Message));
        Assert.Equal(FeedbackKind.Warning, Notices.Notices[1].Kind);
    }

    [Fact]
    public void WhileItRuns_EverythingIsDisabled_AndProgressIsAnnounced()
    {
        var gate = new TaskCompletionSource();
        var api = new StubEmailIngestionApiClient([Ready("Flight 1", 14), Ready("Hotel 2", 15)]) { ConfirmGate = _ => gate.Task };
        var cut = RenderInbox(api);

        cut.Find("[data-testid='draft-bulk-add']").Click();
        _ = cut.Find("#draft-bulk-confirm").ClickAsync(new());

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("Adding 1 of 2", cut.Find("dialog[data-testid='draft-bulk-summary'] [role='status']").TextContent, StringComparison.Ordinal);
            Assert.True(cut.Find("#draft-bulk-confirm").HasAttribute("disabled"));
            Assert.True(cut.Find("#draft-bulk-cancel").HasAttribute("disabled"));
            Assert.All(cut.FindAll(".draft-review-actions .btn-primary, .draft-review-actions .btn-outline-danger"), b => Assert.True(b.HasAttribute("disabled")));
            Assert.True(cut.Find(".card-header button").HasAttribute("disabled"));
        });

        gate.SetResult();
        cut.WaitForAssertion(() => Assert.Equal(2, api.Confirmed.Count));
    }

    [Fact]
    public async Task LeavingThePageMidRun_SendsNothingFurther_AndKeepsWhatWasConfirmed()
    {
        var gate = new TaskCompletionSource();
        StubEmailIngestionApiClient? api = null;
        api = new StubEmailIngestionApiClient([Ready("Flight 1", 14), Ready("Hotel 2", 15), Ready("Car 3", 16)])
        {
            ConfirmGate = _ => api!.Confirmed.Count == 0 ? gate.Task : Task.CompletedTask
        };
        var cut = RenderInbox(api);
        cut.Find("[data-testid='draft-bulk-add']").Click();
        var run = cut.Find("#draft-bulk-confirm").ClickAsync(new());
        cut.WaitForAssertion(() => Assert.Contains("Adding 1 of 3", cut.Markup, StringComparison.Ordinal));

        await DisposeComponentsAsync();
        gate.SetResult();
        try { await run; } catch (ObjectDisposedException) { /* the page is gone, which is the point */ }

        Assert.Single(api.Confirmed);
        Assert.Empty(Notices.Notices);
    }

    // ---- Discard ----

    [Fact]
    public void Discard_NeverSendsARequestWithoutConfirmation()
    {
        var api = new StubEmailIngestionApiClient([Ready("Flight 1", 14)]);
        var cut = RenderInbox(api);

        cut.Find(".draft-review-actions .btn-outline-danger").Click();
        Assert.Empty(api.Discarded);
        Assert.Contains("Flight 1", cut.Find("dialog[data-testid='draft-discard-confirm']").TextContent, StringComparison.Ordinal);
        cut.Find("#draft-discard-cancel").Click();

        Assert.Empty(api.Discarded);
        Assert.Single(cut.FindAll(".draft-review-card"));
    }
}
