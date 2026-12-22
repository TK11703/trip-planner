using Bunit;
using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using TripPlanner.Contracts.EmailIngestion;
using TripPlanner.Contracts.Errors;
using TripPlanner.Contracts.TripItems;
using TripPlanner.Contracts.Trips;
using TripPlanner.Web.Components.Pages.EmailIngestion;
using TripPlanner.Web.Components.EmailIngestion;
using TripPlanner.Web.Components.Shared;
using TripPlanner.Web.Features.EmailIngestion;
using TripPlanner.Web.Features.InboxHistory;
using TripPlanner.Web.Features.Profile;
using TripPlanner.Web.Features.Timezones;
using TripPlanner.Web.Features.Trips;
using TripPlanner.Web.Tests.Infrastructure;
using TripPlanner.Web.Tests.Profile;
using Xunit;

namespace TripPlanner.Web.Tests.EmailIngestion;

/// <summary>
/// The review surface survived the move to relayed ingestion (FR-024): travelers can still see
/// what arrived, review drafts, and act on them.
/// </summary>
public class InboxReviewPageTests : BunitContext
{
    public InboxReviewPageTests()
    {
        Services.AddSingleton<IProfileApiClient>(new RecordingProfileApiClient(ProfileTestData.CompleteProfile()));
        Services.AddSingleton<TripPlanner.Web.Features.Feedback.IFeedbackService, TripPlanner.Web.Features.Feedback.FeedbackService>();
        Services.AddScoped<TripPlanner.Web.Features.EmailIngestion.IDraftConfirmationService, TripPlanner.Web.Features.EmailIngestion.DraftConfirmationService>();
    }

    private static ParsedItemDraftDto Draft(Guid? tripId = null, Guid? legId = null, DateTime? start = null, DraftPlacement? placement = null) =>
        new(Guid.NewGuid(), Guid.NewGuid(), tripId, legId, "flight", "Flight ABC123", "SEA",
            start, "America/Los_Angeles", null, null, "ABC123", null, 0.92,
            ReviewStatus.PendingReview, DateTimeOffset.UtcNow, placement);

    private static PlacementCandidate Candidate(string tripName, string legTitle, int startDay, int endDay) =>
        new(Guid.NewGuid(), tripName, Guid.NewGuid(), legTitle,
            new DateTimeOffset(2026, 8, startDay, 0, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 8, endDay, 0, 0, 0, TimeSpan.Zero));

    [Fact]
    public void DraftsDescriptionExplainsTheSourceAndReviewProcessEvenWhenEmpty()
    {
        Services.AddSingleton<IEmailIngestionApiClient>(new StubEmailIngestionApiClient([]));

        var cut = Render<InboxDrafts>();

        Assert.Equal(
            "These draft trip items were extracted from booking confirmation emails forwarded to your trip inbox. Review and edit the details, then confirm to add them to your itinerary or discard items you don't need.",
            cut.Find(".inbox-drafts-page > .entry-page-tools > .entry-page-subtitle").TextContent);
        Assert.NotNull(cut.Find(".entry-page-tools + .card.tp-table-card > .card-header"));
        Assert.Empty(cut.FindAll(".entry-page-actions"));
    }

    [Fact]
    public void HistoryDescriptionDistinguishesEmailsFromDraftTripItemsEvenWhenEmpty()
    {
        Services.AddSingleton<IInboxHistoryApiClient>(new StubInboxHistoryApiClient([]));

        var cut = Render<InboxHistory>();

        Assert.Equal(
            "View emails received by your trip inbox, including who sent them, when they arrived, and their processing status. Review extracted trip items on the Drafts page.",
            cut.Find(".inbox-history-page > .entry-page-tools > .entry-page-subtitle").TextContent);
        Assert.NotNull(cut.Find(".entry-page-tools + .card.tp-table-card > .card-header"));
        Assert.Empty(cut.FindAll(".entry-page-actions"));
    }

    [Fact]
    public void DraftsPageListsPendingItemsForReview()
    {
        var draft = Draft(Guid.NewGuid(), Guid.NewGuid(), new DateTime(2026, 8, 12, 9, 30, 0));
        Services.AddSingleton<IEmailIngestionApiClient>(new StubEmailIngestionApiClient([draft]));

        var cut = Render<InboxDrafts>();

        cut.WaitForAssertion(() =>
        {
            Assert.Equal(["Home", "Inbox"], cut.FindAll(".breadcrumb-item").Select(item => item.TextContent.Trim()));
            Assert.Equal("/", cut.Find(".entry-breadcrumb a").GetAttribute("href"));
            Assert.Equal("Inbox", cut.Find(".entry-breadcrumb [aria-current='page']").TextContent);
            Assert.NotNull(cut.Find("section.inbox-drafts-page > header.entry-page-heading:first-of-type > nav.entry-breadcrumb"));
            Assert.Equal("Review Draft Trip Items", cut.Find("header.entry-page-heading h1").TextContent);
            Assert.Single(cut.FindAll("h1"));
            Assert.Equal("-1", cut.Find("h1").GetAttribute("tabindex"));
            Assert.Equal("inbox", cut.FindComponent<EntryPageHeading>().Instance.Icon);
            Assert.NotNull(cut.Find(".entry-page-icon svg[aria-hidden='true'] rect"));
            Assert.Empty(cut.FindAll(".entry-page-actions"));
            Assert.NotNull(cut.Find(".inbox-drafts-page > .card.tp-table-card > .card-header [role='toolbar'].justify-content-end[aria-label='Inbox draft actions']"));
            Assert.Equal("Refresh", cut.Find(".card-header button.btn-sm").TextContent);
            Assert.Equal("/inbox/history", cut.Find(".card-header a.btn-sm").GetAttribute("href"));
            Assert.Equal("History", cut.Find(".card-header a svg + span:not(.visually-hidden)").TextContent);
            Assert.NotNull(cut.Find($".inbox-drafts-page > .card.tp-table-card > .card-body.p-3 > section[data-testid='draft-group-ready'] > ul > li#draft-{draft.ParsedItemDraftId}"));
            Assert.Equal(["Refresh pending inbox items", "View received emails and their processing status",
                "Confirm this parsed item and add it to its trip", "Edit this parsed item before confirming",
                "Discard this parsed item without adding it to a trip"],
                cut.FindAll(".btn").Select(control => control.GetAttribute("title")));
            Assert.All(cut.FindAll(".btn"), control => Assert.NotNull(control.QuerySelector("svg[aria-hidden='true']")));

            // Every action is a labeled button whose accessible name carries the draft title.
            var actions = cut.FindAll(".draft-review-actions .btn");
            Assert.Equal(["Add to itinerary", "Edit", "Discard"], actions.Select(a => a.FirstChild!.NextSibling!.TextContent.Trim()).ToArray());
            Assert.All(actions, action => Assert.Contains(" (Flight ABC123)", action.TextContent, StringComparison.Ordinal));
            Assert.Contains("Flight ABC123", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("ABC123", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("Add to itinerary", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("Discard", cut.Markup, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void ADraftWithoutATripCannotBeConfirmedFromTheUi()
    {
        Services.AddSingleton<IEmailIngestionApiClient>(new StubEmailIngestionApiClient([Draft()]));

        var cut = Render<InboxDrafts>();

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("Add a start date and time zone", cut.Find("[data-testid='draft-group-details']").TextContent, StringComparison.Ordinal);
            var confirm = cut.FindAll("button").Single(b => b.TextContent.Contains("Add to itinerary", StringComparison.Ordinal));
            Assert.True(confirm.HasAttribute("disabled"));
        });
    }

    [Fact]
    public void DiscardingADraftRemovesItFromTheQueue()
    {
        var client = new StubEmailIngestionApiClient([Draft(Guid.NewGuid(), Guid.NewGuid(), new DateTime(2026, 8, 12, 9, 30, 0))]);
        Services.AddSingleton<IEmailIngestionApiClient>(client);
        JSInterop.Mode = JSRuntimeMode.Loose;

        var cut = Render<InboxDrafts>();
        cut.WaitForAssertion(() => Assert.Contains("Flight ABC123", cut.Markup, StringComparison.Ordinal));

        cut.FindAll("button").Single(b => b.TextContent.Contains("Discard", StringComparison.Ordinal)).Click();
        Assert.Empty(client.Discarded);
        Assert.Contains("Flight ABC123", cut.Find("[data-testid='draft-discard-confirm']").TextContent, StringComparison.Ordinal);
        cut.Find("#draft-discard-confirm").Click();

        cut.WaitForAssertion(() => Assert.Contains("No items are waiting for review", cut.Markup, StringComparison.Ordinal));
        Assert.NotNull(cut.Find(".alert.alert-info svg"));
        Assert.Equal(["Home", "Inbox"], cut.FindAll(".breadcrumb-item").Select(item => item.TextContent.Trim()));
        Assert.Single(client.Discarded);
        var notice = Assert.Single(Services.GetRequiredService<TripPlanner.Web.Features.Feedback.IFeedbackService>().Notices);
        Assert.Equal("Draft discarded", notice.Message);
    }

    [Fact]
    public void KeepingADraftInTheDiscardDialogChangesNothing()
    {
        var client = new StubEmailIngestionApiClient([Draft(Guid.NewGuid(), Guid.NewGuid(), new DateTime(2026, 8, 12, 9, 30, 0))]);
        Services.AddSingleton<IEmailIngestionApiClient>(client);
        JSInterop.Mode = JSRuntimeMode.Loose;
        var cut = Render<InboxDrafts>();
        cut.WaitForAssertion(() => Assert.Contains("Flight ABC123", cut.Markup, StringComparison.Ordinal));

        cut.FindAll("button").Single(b => b.TextContent.Contains("Discard", StringComparison.Ordinal)).Click();
        cut.Find("#draft-discard-cancel").Click();

        Assert.Empty(cut.FindAll("dialog"));
        Assert.Empty(client.Discarded);
        Assert.Contains("Flight ABC123", cut.Markup, StringComparison.Ordinal);
        Assert.Empty(Services.GetRequiredService<TripPlanner.Web.Features.Feedback.IFeedbackService>().Notices);
    }

    [Fact]
    public void AFailedDiscardKeepsTheDialogOpenWithAnError()
    {
        var client = new StubEmailIngestionApiClient([Draft(Guid.NewGuid(), Guid.NewGuid(), new DateTime(2026, 8, 12, 9, 30, 0))])
        {
            DiscardResult = Task.FromResult(false)
        };
        Services.AddSingleton<IEmailIngestionApiClient>(client);
        JSInterop.Mode = JSRuntimeMode.Loose;
        var cut = Render<InboxDrafts>();
        cut.WaitForAssertion(() => Assert.Contains("Flight ABC123", cut.Markup, StringComparison.Ordinal));

        cut.FindAll("button").Single(b => b.TextContent.Contains("Discard", StringComparison.Ordinal)).Click();
        cut.Find("#draft-discard-confirm").Click();

        cut.WaitForAssertion(() => Assert.Contains("could not be discarded", cut.Find("dialog [role='alert']").TextContent, StringComparison.Ordinal));
        Assert.Empty(Services.GetRequiredService<TripPlanner.Web.Features.Feedback.IFeedbackService>().Notices);
    }

    [Fact]
    public void AnEmptyQueueExplainsHowMessagesArrive()
    {
        Services.AddSingleton<IEmailIngestionApiClient>(new StubEmailIngestionApiClient([]));

        var cut = Render<InboxDrafts>();

        cut.WaitForAssertion(() => Assert.Contains("No items are waiting for review", cut.Markup, StringComparison.Ordinal));
        Assert.NotNull(cut.Find(".inbox-drafts-page > .card.tp-table-card > .card-body.p-3 > .alert-info[role='status']"));
        Assert.False(cut.Find(".card-header button.btn-sm").HasAttribute("disabled"));
        Assert.Equal("/inbox/history", cut.Find(".card-header a.btn-sm").GetAttribute("href"));
    }

    [Fact]
    public async Task LoadingDraftsKeepsTheToolbarInTheCardHeader()
    {
        var pending = new TaskCompletionSource<IReadOnlyList<ParsedItemDraftDto>>();
        Services.AddSingleton<IEmailIngestionApiClient>(new StubEmailIngestionApiClient([]) { DraftsResult = pending.Task });

        var cut = Render<InboxDrafts>();

        Assert.Equal("Loading drafts...", cut.Find(".tp-table-card > .card-body > [role='status']").TextContent);
        Assert.True(cut.Find(".card-header button.btn-sm").HasAttribute("disabled"));
        Assert.Equal("/inbox/history", cut.Find(".card-header a.btn-sm").GetAttribute("href"));
        pending.SetResult([]);
        await cut.InvokeAsync(() => Task.CompletedTask);
        cut.WaitForAssertion(() => Assert.False(cut.Find(".card-header button").HasAttribute("disabled")));
    }

    [Fact]
    public void DraftLoadFailureAppearsInsideTheThemedCard()
    {
        Services.AddSingleton<IEmailIngestionApiClient>(new StubEmailIngestionApiClient([])
        {
            DraftsResult = Task.FromException<IReadOnlyList<ParsedItemDraftDto>>(new HttpRequestException("Connection failed"))
        });

        var cut = Render<InboxDrafts>();

        cut.WaitForAssertion(() =>
        {
            Assert.Equal("We couldn't load your draft items. Please try again.",
                cut.Find(".tp-table-card > .card-body > .alert-warning[role='alert']").TextContent);
            Assert.False(cut.Find(".card-header button.btn-sm").HasAttribute("disabled"));
            Assert.Equal("/inbox/history", cut.Find(".card-header a.btn-sm").GetAttribute("href"));
        });
    }

    // Feature 024: the review queue proposes a home for each draft, but the traveler always has
    // the last word — nothing reaches the timeline without a Confirm click (FR-004 to FR-006).
    [Fact]
    public void AnUnambiguousMatchArrivesPreSelectedAndReadyToConfirm()
    {
        var candidate = Candidate("West Coast, August", "San Francisco", 12, 16);
        var draft = Draft(start: new DateTime(2026, 8, 13, 15, 0, 0), placement: new DraftPlacement(
            DraftPlacementStatus.Matched, candidate.TripId, candidate.TripLegId, [candidate]));
        Services.AddSingleton<IEmailIngestionApiClient>(new StubEmailIngestionApiClient([draft]));

        var cut = Render<InboxDrafts>();

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("West Coast, August", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("San Francisco", cut.Markup, StringComparison.Ordinal);
            Assert.Equal("Goes on West Coast, August, San Francisco", Squash(cut.Find("[data-placement='matched']").TextContent));
            var confirm = cut.FindAll("button").Single(b => b.TextContent.Contains("Add to itinerary", StringComparison.Ordinal));
            Assert.False(confirm.HasAttribute("disabled"));
        });
    }

    [Fact]
    public void ConfirmingAMatchedDraftWritesThePlacementTheTravelerSaw()
    {
        var candidate = Candidate("West Coast, August", "San Francisco", 12, 16);
        var draft = Draft(start: new DateTime(2026, 8, 13, 15, 0, 0), placement: new DraftPlacement(
            DraftPlacementStatus.Matched, candidate.TripId, candidate.TripLegId, [candidate])) with { EstimatedCost = 75.25m };
        var client = new StubEmailIngestionApiClient([draft]);
        Services.AddSingleton<IEmailIngestionApiClient>(client);

        var cut = Render<InboxDrafts>();
        cut.WaitForAssertion(() => Assert.Contains("San Francisco", cut.Markup, StringComparison.Ordinal));

        Assert.Empty(client.Updated);

        cut.FindAll("button").Single(b => b.TextContent.Contains("Add to itinerary", StringComparison.Ordinal)).Click();

        cut.WaitForAssertion(() =>
        {
            var (draftId, request) = Assert.Single(client.Updated);
            Assert.Equal(draft.ParsedItemDraftId, draftId);
            Assert.Equal(candidate.TripId, request.TripId);
            Assert.Equal(candidate.TripLegId, request.TripLegId);
            Assert.Equal(75.25m, request.EstimatedCost);
        });
    }

    [Fact]
    public void AnAmbiguousMatchLeavesTheChoiceToTheTraveler()
    {
        var first = Candidate("West Coast, August", "San Francisco", 12, 16);
        var second = Candidate("West Coast, August", "Napa", 13, 15);
        var draft = Draft(start: new DateTime(2026, 8, 14, 15, 0, 0), placement: new DraftPlacement(
            DraftPlacementStatus.Ambiguous, null, null, [first, second]));
        Services.AddSingleton<IEmailIngestionApiClient>(new StubEmailIngestionApiClient([draft]));

        var cut = Render<InboxDrafts>();

        cut.WaitForAssertion(() =>
        {
            Assert.Equal("Choose where this belongs", Squash(cut.Find("[data-placement='ambiguous-status']").TextContent));
            Assert.Contains("Napa", cut.Markup, StringComparison.Ordinal);
            var confirm = cut.FindAll("button").Single(b => b.TextContent.Contains("Add to itinerary", StringComparison.Ordinal));
            Assert.True(confirm.HasAttribute("disabled"));
        });
    }

    [Fact]
    public void ChoosingALegForAnAmbiguousDraftUnlocksConfirm()
    {
        var first = Candidate("West Coast, August", "San Francisco", 12, 16);
        var second = Candidate("West Coast, August", "Napa", 13, 15);
        var draft = Draft(start: new DateTime(2026, 8, 14, 15, 0, 0), placement: new DraftPlacement(
            DraftPlacementStatus.Ambiguous, null, null, [first, second]));
        var client = new StubEmailIngestionApiClient([draft]);
        Services.AddSingleton<IEmailIngestionApiClient>(client);

        var cut = Render<InboxDrafts>();
        cut.WaitForAssertion(() => Assert.Contains("Napa", cut.Markup, StringComparison.Ordinal));

        cut.Find("select").Change(second.TripLegId.ToString());

        var confirm = cut.FindAll("button").Single(b => b.TextContent.Contains("Add to itinerary", StringComparison.Ordinal));
        Assert.False(confirm.HasAttribute("disabled"));

        confirm.Click();

        cut.WaitForAssertion(() =>
        {
            var (_, request) = Assert.Single(client.Updated);
            Assert.Equal(second.TripLegId, request.TripLegId);
        });
    }

    [Fact]
    public void ADraftWithNothingToMatchOnSaysWhatIsMissing()
    {
        var draft = Draft(placement: new DraftPlacement(DraftPlacementStatus.InsufficientData, null, null, []));
        Services.AddSingleton<IEmailIngestionApiClient>(new StubEmailIngestionApiClient([draft]));

        var cut = Render<InboxDrafts>();

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("Add a start date and time zone", cut.Markup, StringComparison.Ordinal);
            var confirm = cut.FindAll("button").Single(b => b.TextContent.Contains("Add to itinerary", StringComparison.Ordinal));
            Assert.True(confirm.HasAttribute("disabled"));
        });
    }

    // FR-009 / FR-010: the two gap outcomes read differently, because the traveler's next move
    // differs — add a leg, versus check the dates.
    [Fact]
    public void AGapBetweenLegsAndAnUnplannedDateReadDifferently()
    {
        var inAGap = Draft(start: new DateTime(2026, 8, 17, 15, 0, 0), placement:
            new DraftPlacement(DraftPlacementStatus.NoLegCovers, null, null, []));
        var unplanned = Draft(start: new DateTime(2027, 4, 2, 15, 0, 0), placement:
            new DraftPlacement(DraftPlacementStatus.OutsideTripDates, null, null, []));
        Services.AddSingleton<IEmailIngestionApiClient>(new StubEmailIngestionApiClient([inAGap, unplanned]));

        var cut = Render<InboxDrafts>();

        cut.WaitForAssertion(() =>
        {
            var gap = Squash(cut.Find("[data-placement='no-leg-covers']").TextContent);
            Assert.Equal("No leg covers these dates. Add a leg, or choose a trip.", gap);

            var outside = Squash(cut.Find("[data-placement='outside-trip-dates']").TextContent);
            Assert.Equal("Dates fall outside your trips", outside);
        });
    }

    /// <summary>Razor markup wraps and indents; compare on the words the traveler actually reads.</summary>
    private static string Squash(string text) => System.Text.RegularExpressions.Regex.Replace(text, @"\s+", " ").Trim();

    // FR-011: a trip is enough to confirm; the leg can come later.
    [Fact]
    public void ADraftOnATripWithNoLegCanStillBeConfirmed()
    {
        var draft = Draft(Guid.NewGuid(), start: new DateTime(2026, 8, 17, 15, 0, 0), placement:
            new DraftPlacement(DraftPlacementStatus.NoLegCovers, null, null, []));
        Services.AddSingleton<IEmailIngestionApiClient>(new StubEmailIngestionApiClient([draft]));

        var cut = Render<InboxDrafts>();

        cut.WaitForAssertion(() =>
        {
            var confirm = cut.FindAll("button").Single(b => b.TextContent.Contains("Add to itinerary", StringComparison.Ordinal));
            Assert.False(confirm.HasAttribute("disabled"));
        });
    }

    // ---- Correcting a wrong placement before confirming (US3) -----------------------------

    private static TripSummary Trip(Guid tripId, string name, TripAccessLevel access = TripAccessLevel.Owner) =>
        new(tripId, name, new DateOnly(2026, 8, 10), new DateOnly(2026, 8, 20),
            DateTimeOffset.UtcNow, 0, access, access == TripAccessLevel.Owner);

    private static TripDetail Detail(Guid tripId, string name, params TripLegDto[] legs) =>
        new(tripId, name, null, new DateOnly(2026, 8, 10), new DateOnly(2026, 8, 20),
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, legs, Array.Empty<TrackedItemDto>());

    private static TripLegDto Leg(Guid tripId, string title, int startDay, int endDay, int sortOrder = 0,
        string? legKind = null, string? transportationMode = null) =>
        new(Guid.NewGuid(), tripId, title, null, null,
            new DateTime(2026, 8, startDay, 0, 0, 0), "UTC", null,
            new DateTime(2026, 8, endDay, 23, 59, 0), "UTC", null, null, sortOrder,
            legKind, transportationMode);

    private (IRenderedComponent<DraftEditForm> Cut, StubEmailIngestionApiClient Ingestion, StubTripApiClient Trips)
        RenderQueueWithEditableTrips(ParsedItemDraftDto draft, params (TripSummary Summary, TripDetail Detail)[] trips)
    {
        var ingestion = new StubEmailIngestionApiClient([draft]);
        var tripClient = new StubTripApiClient([.. trips.Select(t => t.Summary)]);
        foreach (var (summary, detail) in trips)
        {
            tripClient.Details[summary.TripId] = detail;
        }

        Services.AddSingleton<IEmailIngestionApiClient>(ingestion);
        Services.AddSingleton<ITripApiClient>(tripClient);
        Services.AddSingleton<ITimezoneOptionsProvider>(new TimezoneOptionsProvider());

        var cut = Render<DraftEditForm>(parameters => parameters.Add(component => component.Draft, draft));
        cut.WaitForAssertion(() => Assert.Contains("Flight ABC123", cut.Markup, StringComparison.Ordinal));
        return (cut, ingestion, tripClient);
    }

    [Theory]
    [InlineData("Flight ABC123")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void EditPageBreadcrumbEndsAtDraftNameOrShortId(string? title)
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var draft = Draft() with { Title = title };
        Services.AddSingleton<IEmailIngestionApiClient>(new StubEmailIngestionApiClient([draft]));
        Services.AddSingleton<ITripApiClient>(new StubTripApiClient());
        Services.AddSingleton<ITimezoneOptionsProvider>(new TimezoneOptionsProvider());

        var cut = Render<EditDraft>(parameters => parameters.Add(page => page.DraftId, draft.ParsedItemDraftId));
        var expectedName = string.IsNullOrWhiteSpace(title)
            ? $"Draft {draft.ParsedItemDraftId.ToString("N")[..8]}"
            : title;

        cut.WaitForAssertion(() =>
        {
            Assert.NotNull(cut.Find("#draft-title"));
            Assert.Equal(["Home", "Inbox", "Drafts", expectedName],
                cut.FindAll(".breadcrumb-item").Select(item => item.TextContent.Trim()));
            var current = cut.Find(".breadcrumb-item[aria-current='page']");
            Assert.Equal(expectedName, current.TextContent);
            Assert.Null(current.QuerySelector("a"));
            Assert.Equal(["/", "/inbox/drafts", "/inbox/drafts"],
                cut.FindAll(".breadcrumb-item a").Select(link => link.GetAttribute("href")));
            Assert.Equal("Edit draft", cut.Find("h1").TextContent);
        });
    }

    // FR-016: the traveler can reopen a draft and take the placement decision themselves.
    [Fact]
    public void EditFormLoadsFromAnAuthorizedDraft()
    {
        var tripId = Guid.NewGuid();
        var draft = Draft(tripId, start: new DateTime(2026, 8, 12, 9, 30, 0));
        var (cut, _, _) = RenderQueueWithEditableTrips(draft,
            (Trip(tripId, "West Coast"), Detail(tripId, "West Coast", Leg(tripId, "San Francisco", 11, 14))));


        Assert.Contains("Flight ABC123", cut.Find("#draft-title").GetAttribute("value")!, StringComparison.Ordinal);
        Assert.Contains("San Francisco", cut.Find("#draft-leg").InnerHtml, StringComparison.Ordinal);
        var actions = cut.Find(".card-footer .entry-form-actions");
        Assert.Contains("justify-content-start", actions.ClassList);
        Assert.Equal(["Save", "Cancel", "Delete"], actions.Children.Select(button => button.TextContent.Trim()));
        Assert.Equal(["Save changes to this draft", "Cancel without saving changes to this draft", "Confirm deletion of this draft"],
            actions.Children.Select(button => button.GetAttribute("title")));
        Assert.Equal(["submit", "button", "button"], actions.Children.Select(button => button.GetAttribute("type")));
        Assert.Contains("btn-outline-secondary", actions.Children[1].ClassList);
        Assert.Contains("btn-outline-danger", cut.Find("#draft-delete").ClassList);
        Assert.Contains("ms-auto", cut.Find("#draft-delete").ClassList);
        Assert.Equal(["save", "cancel", "delete"], cut.FindComponents<ActionIcon>().Select(icon => icon.Instance.Name));
        Assert.All(actions.Children, button =>
        {
            Assert.NotNull(button.QuerySelector("svg.me-1.align-text-bottom[aria-hidden='true']"));
            Assert.False(button.HasAttribute("disabled"));
        });
    }

    private IRenderedComponent<EditDraft> RenderDraftDeletionPage(ParsedItemDraftDto draft, StubEmailIngestionApiClient client)
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<IEmailIngestionApiClient>(client);
        Services.AddSingleton<ITripApiClient>(new StubTripApiClient());
        Services.AddSingleton<ITimezoneOptionsProvider>(new TimezoneOptionsProvider());
        Services.GetRequiredService<NavigationManager>().NavigateTo($"/inbox/drafts/{draft.ParsedItemDraftId:D}/edit");
        return Render<EditDraft>(parameters => parameters.Add(page => page.DraftId, draft.ParsedItemDraftId));
    }

    [Fact]
    public void CancellingDraftDeletionKeepsTheDraftAndUnsavedValues()
    {
        var draft = Draft();
        var client = new StubEmailIngestionApiClient([draft]);
        var cut = RenderDraftDeletionPage(draft, client);
        cut.Find("#draft-title").Change("Corrected title");

        cut.Find("#draft-delete").Click();
        Assert.NotNull(cut.Find("dialog[role='alertdialog'][data-testid='draft-delete-confirm']"));
        Assert.Empty(client.Discarded);
        cut.Find(".modal-footer .btn-outline-secondary").Click();

        Assert.Empty(cut.FindAll("dialog"));
        Assert.Empty(client.Discarded);
        Assert.Equal("Corrected title", cut.Find("#draft-title").GetAttribute("value"));
    }

    [Fact]
    public async Task DeletingADraftClearsTheDirtyGuardAndReturnsToInboxWithoutSaving()
    {
        var draft = Draft();
        var client = new StubEmailIngestionApiClient([draft]);
        var cut = RenderDraftDeletionPage(draft, client);
        var guard = cut.FindComponent<EntryNavigationGuard>().Instance;
        await cut.InvokeAsync(guard.MarkDirtyAsync);
        Assert.True(guard.HasUnsavedChanges);

        cut.Find("#draft-delete").Click();
        cut.Find("#draft-delete-confirm").Click();

        cut.WaitForAssertion(() =>
        {
            Assert.Equal(draft.ParsedItemDraftId, Assert.Single(client.Discarded));
            Assert.False(guard.HasUnsavedChanges);
            Assert.False(guard.IsSubmitting);
            Assert.EndsWith("/inbox/drafts", Services.GetRequiredService<NavigationManager>().Uri, StringComparison.Ordinal);
        });
        Assert.Empty(client.Updated);
        Assert.Empty(await client.GetDraftsAsync());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FailedDraftDeletionKeepsTheFormAndAllowsRetry(bool throws)
    {
        var draft = Draft();
        var client = new StubEmailIngestionApiClient([draft])
        {
            DiscardResult = throws
                ? Task.FromException<bool>(new HttpRequestException("The service is unavailable."))
                : Task.FromResult(false)
        };
        var cut = RenderDraftDeletionPage(draft, client);
        var originalUri = Services.GetRequiredService<NavigationManager>().Uri;
        cut.Find("#draft-title").Change("Corrected title");
        cut.Find("#draft-delete").Click();
        cut.Find("#draft-delete-confirm").Click();

        cut.WaitForAssertion(() =>
        {
            Assert.Contains(throws ? "The service is unavailable." : "The draft could not be deleted.",
                cut.Find("dialog [role='alert']").TextContent, StringComparison.Ordinal);
            Assert.False(cut.Find("#draft-delete-confirm").HasAttribute("disabled"));
        });
        Assert.Equal(originalUri, Services.GetRequiredService<NavigationManager>().Uri);
        Assert.Empty(client.Discarded);
        Assert.Equal("Corrected title", cut.Find("#draft-title").GetAttribute("value"));
        Assert.False(cut.FindComponent<EntryNavigationGuard>().Instance.IsSubmitting);

        client.DiscardResult = Task.FromResult(true);
        cut.Find("#draft-delete-confirm").Click();
        cut.WaitForAssertion(() => Assert.Equal(draft.ParsedItemDraftId, Assert.Single(client.Discarded)));
    }

    [Fact]
    public async Task PendingDraftDeletionDisablesActionsAndBlocksConcurrentSaveAndNavigation()
    {
        var draft = Draft();
        var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var client = new StubEmailIngestionApiClient([draft]) { DiscardResult = completion.Task };
        var cut = RenderDraftDeletionPage(draft, client);
        cut.Find("#draft-delete").Click();

        var deletion = cut.Find("#draft-delete-confirm").ClickAsync(new());
        cut.WaitForAssertion(() => Assert.All(cut.FindAll(".entry-form-actions button, dialog button"),
            button => Assert.True(button.HasAttribute("disabled"))));
        Assert.Equal("Deleting...", cut.Find("#draft-delete-confirm").TextContent.Trim());
        Assert.False(await cut.FindComponent<EntryNavigationGuard>().Instance.CanNavigateAwayAsync());
        cut.Find("form").Submit();
        Assert.Empty(client.Updated);

        completion.SetResult(true);
        await deletion;
        cut.WaitForAssertion(() => Assert.Single(client.Discarded));
    }

    [Fact]
    public void MissingDraftDoesNotOfferDeletion()
    {
        var draft = Draft();
        var cut = RenderDraftDeletionPage(draft, new StubEmailIngestionApiClient([]));

        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll("#draft-delete")));
        Assert.Empty(cut.FindAll("form"));
    }

    [Theory]
    [InlineData(DraftOutcome.Item)]
    [InlineData(DraftOutcome.Leg)]
    public void TripSelectorIsFirstFieldBeforeBookingOutcome(DraftOutcome outcome)
    {
        var draft = Draft() with { ProposedOutcome = outcome };
        var (cut, _, _) = RenderQueueWithEditableTrips(draft);

        var rows = cut.FindAll("form > .card-body > .mb-3");
        Assert.Same(rows[0], cut.Find("#draft-trip").ParentElement);
        Assert.NotNull(rows[1].QuerySelector("#draft-outcome-leg"));
        Assert.Equal("draft-trip", cut.FindAll("form input, form select, form textarea")[0].Id);

        cut.Find(outcome == DraftOutcome.Item ? "#draft-outcome-leg" : "#draft-outcome-item").Change(true);

        Assert.NotNull(cut.Find("form > .card-body > .mb-3").QuerySelector("#draft-trip"));
    }

    [Theory]
    [InlineData(DraftOutcome.Item)]
    [InlineData(DraftOutcome.Leg)]
    public void DraftFormGroupsDateAndTimezoneRowsInScheduleCard(DraftOutcome outcome)
    {
        var draft = Draft() with { ProposedOutcome = outcome };
        var (cut, _, _) = RenderQueueWithEditableTrips(draft);

        var schedule = cut.Find("#draft-schedule.card.bg-body-tertiary.shadow-none.mb-3[role='group'][aria-label='Schedule']");
        var body = Assert.Single(schedule.Children);
        Assert.Contains("card-body", body.ClassList);
        Assert.Contains("p-3", body.ClassList);
        Assert.Equal(2, body.Children.Length);
        Assert.Empty(cut.FindAll("form > .card-body .mb-2, form > .card-body .row.g-2"));
        Assert.All(cut.FindAll("form > .card-body > .row"), row =>
        {
            Assert.Contains("gx-2", row.ClassList);
            Assert.Contains("gy-3", row.ClassList);
            Assert.Contains("mb-3", row.ClassList);
        });
        var startRow = cut.Find("#draft-start").Closest(".row");
        var endRow = cut.Find("#draft-end").Closest(".row");
        Assert.NotNull(startRow);
        Assert.NotNull(endRow);
        Assert.NotSame(startRow, endRow);
        Assert.Same(body, startRow.ParentElement);
        Assert.Same(body, endRow.ParentElement);
        Assert.Contains("mb-3", startRow.ClassList);

        foreach (var (row, dateId, zoneId) in new[]
        {
            (startRow, "draft-start", "draft-start-tz"),
            (endRow, "draft-end", "draft-end-tz")
        })
        {
            Assert.Equal(2, row.Children.Length);
            Assert.Contains("gx-2", row.ClassList);
            Assert.Contains("gy-3", row.ClassList);
            Assert.All(row.Children, column =>
            {
                Assert.Contains("col-12", column.ClassList);
                Assert.Contains("col-md-6", column.ClassList);
            });
            Assert.NotNull(row.Children[0].QuerySelector($"#{dateId}"));
            Assert.NotNull(row.Children[1].QuerySelector($"#{zoneId}"));
            Assert.NotNull(row.Children[0].QuerySelector($"label[for='{dateId}']"));
            Assert.NotNull(row.Children[1].QuerySelector($"label[for='{zoneId}']"));
        }
    }

    // FR-018: a leg belonging to the trip the traveler just left would send the item somewhere
    // they did not choose, so the leg list is rebuilt and the stale choice dropped.
    [Fact]
    public void ChangingTheTripRepopulatesTheLegListAndClearsThePriorLeg()
    {
        var westId = Guid.NewGuid();
        var eastId = Guid.NewGuid();
        var westLeg = Leg(westId, "San Francisco", 11, 14);
        var eastLeg = Leg(eastId, "Boston", 11, 14);
        var draft = Draft(westId, westLeg.TripLegId, new DateTime(2026, 8, 12, 9, 30, 0));

        var (cut, _, _) = RenderQueueWithEditableTrips(draft,
            (Trip(westId, "West Coast"), Detail(westId, "West Coast", westLeg)),
            (Trip(eastId, "East Coast"), Detail(eastId, "East Coast", eastLeg)));

                cut.WaitForAssertion(() => Assert.Equal(westLeg.TripLegId.ToString(), cut.Find("#draft-leg").GetAttribute("value")));

        cut.Find("#draft-trip").Change(eastId.ToString());

        cut.WaitForAssertion(() =>
        {
            var legSelect = cut.Find("#draft-leg");
            Assert.Contains("Boston", legSelect.InnerHtml, StringComparison.Ordinal);
            Assert.DoesNotContain("San Francisco", legSelect.InnerHtml, StringComparison.Ordinal);
            Assert.True(string.IsNullOrEmpty(legSelect.GetAttribute("value")));
        });
    }

    // FR-020: the leg's window is the rule the API enforces, so the picker has to offer exactly
    // that range — projected into the draft's own timezone, not the leg's.
    [Fact]
    public void SelectingALegBoundsTheDatePickersToItsWindow()
    {
        var tripId = Guid.NewGuid();
        var leg = Leg(tripId, "San Francisco", 11, 14);
        var draft = Draft(tripId, start: new DateTime(2026, 8, 12, 9, 30, 0));
        var (cut, _, _) = RenderQueueWithEditableTrips(draft,
            (Trip(tripId, "West Coast"), Detail(tripId, "West Coast", leg)));

                cut.Find("#draft-leg").Change(leg.TripLegId.ToString());

        cut.WaitForAssertion(() =>
        {
            // The leg runs Aug 11 00:00 – Aug 14 23:59 UTC; the draft is in Pacific time.
            var start = cut.Find("#draft-start");
            Assert.Equal("2026-08-10T17:00:00", start.GetAttribute("min"));
            Assert.Equal("2026-08-14T16:59:00", start.GetAttribute("max"));

            var end = cut.Find("#draft-end");
            Assert.Equal("2026-08-10T17:00:00", end.GetAttribute("min"));
            Assert.Equal("2026-08-14T16:59:00", end.GetAttribute("max"));
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SelectedLegShowsScheduleNoticeThatUpdatesAndClears(bool preselected)
    {
        var tripId = Guid.NewGuid();
        var first = Leg(tripId, "San Francisco", 11, 14);
        var second = Leg(tripId, "Napa", 15, 18);
        var draft = Draft(tripId, preselected ? first.TripLegId : null,
            new DateTime(2026, 8, 12, 9, 30, 0));
        var (cut, _, _) = RenderQueueWithEditableTrips(draft,
            (Trip(tripId, "West Coast"), Detail(tripId, "West Coast", first, second)));

        if (!preselected)
        {
            Assert.Empty(cut.FindAll("#draft-leg-window-hint"));
            cut.Find("#draft-leg").Change(first.TripLegId.ToString());
        }

        var hint = cut.Find("#draft-schedule > .card-body > #draft-leg-window-hint.alert.alert-primary[role='note']");
        Assert.Equal("draft-leg-window-hint", cut.Find("#draft-schedule > .card-body").Children[0].Id);
        Assert.NotNull(hint.QuerySelector("svg.flex-shrink-0[aria-hidden='true']"));
        var start = new DateTime(2026, 8, 10, 17, 0, 0).ToString("MMM d, yyyy h:mm tt", CultureInfo.CurrentCulture);
        var end = new DateTime(2026, 8, 14, 16, 59, 0).ToString("MMM d, yyyy h:mm tt", CultureInfo.CurrentCulture);
        Assert.Equal(["San Francisco", $"{start} \u2013 {end}"],
            hint.QuerySelectorAll(".badge.tp-badge-primary.text-wrap").Select(badge => badge.TextContent));
        Assert.Contains("Must fall within the", hint.TextContent, StringComparison.Ordinal);
        Assert.Empty(cut.FindAll("#draft-start + .form-text"));

        cut.Find("#draft-leg").Change(second.TripLegId.ToString());
        Assert.Equal("Napa", cut.Find("#draft-leg-window-hint .badge").TextContent);
        Assert.DoesNotContain("San Francisco", cut.Find("#draft-leg-window-hint").TextContent, StringComparison.Ordinal);
        cut.Find("#draft-leg").Change("");
        Assert.Empty(cut.FindAll("#draft-leg-window-hint"));

        cut.Find("#draft-leg").Change(first.TripLegId.ToString());
        cut.Find("#draft-outcome-leg").Change(true);
        Assert.Empty(cut.FindAll("#draft-leg-window-hint"));
    }

    // A parser that found no date leaves the picker sitting on today, which is never inside the
    // trip the traveler then chooses. Choosing a placement seeds the window's start instead.
    [Fact]
    public void ChoosingATripAndLegSeedsAnUndatedDraftIntoThatWindow()
    {
        var tripId = Guid.NewGuid();
        var leg = Leg(tripId, "San Francisco", 11, 14);
        var (cut, _, _) = RenderQueueWithEditableTrips(Draft(),
            (Trip(tripId, "West Coast"), Detail(tripId, "West Coast", leg)));

                Assert.True(string.IsNullOrEmpty(cut.Find("#draft-start").GetAttribute("value")));

        cut.Find("#draft-trip").Change(tripId.ToString());
        cut.WaitForAssertion(() => Assert.Contains("San Francisco", cut.Find("#draft-leg").InnerHtml, StringComparison.Ordinal));
        cut.Find("#draft-leg").Change(leg.TripLegId.ToString());

        cut.WaitForAssertion(() =>
        {
            var start = cut.Find("#draft-start");
            Assert.Equal("2026-08-10T17:00:00", start.GetAttribute("min"));
            Assert.Equal(start.GetAttribute("min"), start.GetAttribute("value"));
        });
    }

    // FR-003: a trip the traveler can only view is not a placement they could complete, so it
    // never appears in the picker.
    [Fact]
    public void AViewerLevelTripIsAbsentFromTheTripPicker()
    {
        var ownedId = Guid.NewGuid();
        var viewerId = Guid.NewGuid();
        var draft = Draft(ownedId, start: new DateTime(2026, 8, 12, 9, 30, 0));

        var (cut, _, _) = RenderQueueWithEditableTrips(draft,
            (Trip(ownedId, "West Coast"), Detail(ownedId, "West Coast", Leg(ownedId, "San Francisco", 11, 14))),
            (Trip(viewerId, "Someone Else's Trip", TripAccessLevel.Viewer), Detail(viewerId, "Someone Else's Trip")));


        var tripSelect = cut.Find("#draft-trip");
        Assert.Contains("West Coast", tripSelect.InnerHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("Someone Else's Trip", tripSelect.InnerHtml, StringComparison.Ordinal);
    }

    // FR-017: every parsed field is editable, and Save persists what the traveler entered.
    [Fact]
    public void SavingTheEditFormPersistsTheEditedFields()
    {
        var tripId = Guid.NewGuid();
        var leg = Leg(tripId, "San Francisco", 11, 14);
        var draft = Draft(tripId, start: new DateTime(2026, 8, 12, 9, 30, 0));
        var (cut, ingestion, _) = RenderQueueWithEditableTrips(draft,
            (Trip(tripId, "West Coast"), Detail(tripId, "West Coast", leg)));

                cut.Find("#draft-title").Change("Flight ABC123 (corrected)");
        cut.Find("#draft-leg").Change(leg.TripLegId.ToString());
        cut.Find("#draft-start-tz").Input("UTC");
        cut.Find(".tp-option-list button").Click();
        cut.Find("form").Submit();

        cut.WaitForAssertion(() =>
        {
            var (_, request) = Assert.Single(ingestion.Updated);
            Assert.Equal("Flight ABC123 (corrected)", request.Title);
            Assert.Equal(tripId, request.TripId);
            Assert.Equal(leg.TripLegId, request.TripLegId);
            Assert.Equal("UTC", request.StartTimeZoneId);
        });
        cut.WaitForAssertion(() => Assert.Contains("Edit parsed item", cut.Markup, StringComparison.Ordinal));
    }

    // FR-022: a refusal is shown against the input the API named, so the traveler can fix it
    // without leaving the queue.
    [Fact]
    public void ARefusedConfirmationIsShownAgainstTheFieldItNames()
    {
        var tripId = Guid.NewGuid();
        var draft = Draft(tripId, Guid.NewGuid(), new DateTime(2026, 8, 12, 9, 30, 0));
        var ingestion = new StubEmailIngestionApiClient([draft])
        {
            NextError = ApiError.ValidationFailed("Start must fall within the trip leg.", "startLocal")
        };
        Services.AddSingleton<IEmailIngestionApiClient>(ingestion);

        var cut = Render<InboxDrafts>();
        cut.WaitForAssertion(() => Assert.Contains("Flight ABC123", cut.Markup, StringComparison.Ordinal));

        cut.FindAll("button").Single(b => b.TextContent.Contains("Add to itinerary", StringComparison.Ordinal)).Click();

        cut.WaitForAssertion(() =>
        {
            var error = cut.Find($"[data-draft-error='{draft.ParsedItemDraftId}']");
            Assert.Contains("Start:", error.TextContent, StringComparison.Ordinal);
            Assert.Contains("Start must fall within the trip leg.", error.TextContent, StringComparison.Ordinal);
        });
        // The draft is still in the queue, because nothing was written.
        Assert.Contains("Flight ABC123", cut.Markup, StringComparison.Ordinal);
    }

    // ---- Feature 025: the draft's leg picker only offers legs that can hold an item --------

    [Theory]
    [InlineData(TransportationModes.Flight)]
    [InlineData(TransportationModes.Train)]
    [InlineData(TransportationModes.Bus)]
    [InlineData(TransportationModes.Boat)]
    public void RestrictedLegsAreAbsentFromTheDraftLegPicker(string mode)
    {
        var tripId = Guid.NewGuid();
        var stay = Leg(tripId, "San Francisco", 11, 14, legKind: TripLegKinds.Stay);
        var restricted = Leg(tripId, "Getting there", 11, 14, sortOrder: 1, legKind: TripLegKinds.Travel, transportationMode: mode);
        var draft = Draft(tripId, start: new DateTime(2026, 8, 12, 9, 30, 0));

        var (cut, _, _) = RenderQueueWithEditableTrips(draft,
            (Trip(tripId, "West Coast"), Detail(tripId, "West Coast", stay, restricted)));


        var legSelect = cut.Find("#draft-leg");
        Assert.Contains("San Francisco", legSelect.InnerHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("Getting there", legSelect.InnerHtml, StringComparison.Ordinal);
    }

    [Fact]
    public void CarLegsRemainAvailableInTheDraftLegPicker()
    {
        var tripId = Guid.NewGuid();
        var car = Leg(tripId, "Road trip", 11, 14, legKind: TripLegKinds.Travel, transportationMode: TransportationModes.Car);
        var draft = Draft(tripId, start: new DateTime(2026, 8, 12, 9, 30, 0));

        var (cut, _, _) = RenderQueueWithEditableTrips(draft,
            (Trip(tripId, "West Coast"), Detail(tripId, "West Coast", car)));


        Assert.Contains("Road trip", cut.Find("#draft-leg").InnerHtml, StringComparison.Ordinal);
    }

    /// <summary>
    /// A trip made only of flights offers no leg at all, and the draft can still be saved
    /// unassigned rather than being stuck in the queue.
    /// </summary>
    [Fact]
    public void ATripOfOnlyRestrictedLegsLeavesTheDraftUnassigned()
    {
        var tripId = Guid.NewGuid();
        var outbound = Leg(tripId, "Outbound flight", 11, 12, legKind: TripLegKinds.Travel, transportationMode: TransportationModes.Flight);
        var inbound = Leg(tripId, "Return flight", 13, 14, sortOrder: 1, legKind: TripLegKinds.Travel, transportationMode: TransportationModes.Flight);
        var draft = Draft(tripId, start: new DateTime(2026, 8, 12, 9, 30, 0));

        var (cut, ingestion, _) = RenderQueueWithEditableTrips(draft,
            (Trip(tripId, "West Coast"), Detail(tripId, "West Coast", outbound, inbound)));


        var legValues = cut.FindAll("#draft-leg option").Select(o => o.GetAttribute("value") ?? string.Empty).ToArray();
        Assert.Equal(new[] { string.Empty }, legValues);

        cut.Find("form").Submit();

        cut.WaitForAssertion(() =>
        {
            var (_, request) = Assert.Single(ingestion.Updated);
            Assert.Equal(tripId, request.TripId);
            Assert.Null(request.TripLegId);
        });
    }

    [Fact]
    public void InboxHistoryShowsWhatArrivedAndItsOutcome()
    {
        var parsed = new InboxEmailDto(Guid.NewGuid(), "traveler@contoso.com", "Flight confirmation", DateTimeOffset.UtcNow, ParseStatus.Parsed);
        var unsupported = new InboxEmailDto(Guid.NewGuid(), "traveler@contoso.com", "Newsletter", DateTimeOffset.UtcNow, ParseStatus.Unsupported);
        Services.AddSingleton<IInboxHistoryApiClient>(new StubInboxHistoryApiClient([parsed, unsupported]));

        var cut = Render<InboxHistory>();

        cut.WaitForAssertion(() =>
        {
            Assert.Equal(["Home", "Inbox", "History"], cut.FindAll(".breadcrumb-item").Select(item => item.TextContent.Trim()));
            Assert.Equal(["/", "/inbox/drafts"], cut.FindAll(".entry-breadcrumb a").Select(link => link.GetAttribute("href")));
            Assert.Equal("History", cut.Find(".entry-breadcrumb [aria-current='page']").TextContent);
            Assert.NotNull(cut.Find("section.inbox-history-page > header.entry-page-heading:first-of-type > nav.entry-breadcrumb"));
            Assert.Equal("Inbox history", cut.Find("header.entry-page-heading h1").TextContent);
            Assert.Single(cut.FindAll("h1"));
            Assert.Equal("-1", cut.Find("h1").GetAttribute("tabindex"));
            Assert.Equal("inbox", cut.FindComponent<EntryPageHeading>().Instance.Icon);
            Assert.NotNull(cut.Find(".entry-page-icon svg[aria-hidden='true'] rect"));
            Assert.Empty(cut.FindAll(".entry-page-actions"));
            Assert.NotNull(cut.Find(".card > .card-header [role='toolbar'].justify-content-end[aria-label='Inbox history actions']"));
            Assert.Equal("Refresh", cut.Find(".card-header button").TextContent);
            Assert.Equal("/inbox/drafts", cut.Find(".card-header a").GetAttribute("href"));
            Assert.Equal("Drafts", cut.Find(".card-header a svg + span:not(.visually-hidden)").TextContent);
            Assert.NotNull(cut.Find(".card.tp-table-card > .card-body.p-0 > .table-responsive > table.tp-card-table.mb-0[aria-label='Inbox email history']"));
            Assert.Equal(2, cut.FindAll(".card tbody tr").Count);
            Assert.NotNull(cut.Find("table.table-striped.table-hover.align-middle:not(.table-sm)"));
            Assert.Equal(["Refresh inbox email history", "Review parsed items waiting for confirmation",
                "Try processing this email again"],
                cut.FindAll(".btn").Select(control => control.GetAttribute("title")));
            Assert.All(cut.FindAll(".btn"), control =>
            {
                Assert.NotNull(control.QuerySelector("svg[aria-hidden='true']"));
                var label = control.QuerySelector("span");
                Assert.NotNull(label);
                Assert.False(string.IsNullOrWhiteSpace(label.TextContent));
                Assert.Equal(label.TextContent.Trim(), control.TextContent.Trim());
            });
            Assert.Contains("Flight confirmation", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("Newsletter", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("Parsed", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("Unsupported", cut.Markup, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void EmptyInboxHistoryKeepsActionsInsideTheCard()
    {
        Services.AddSingleton<IInboxHistoryApiClient>(new StubInboxHistoryApiClient([]));

        var cut = Render<InboxHistory>();

        cut.WaitForAssertion(() =>
        {
            Assert.Equal("No emails have been received yet.", cut.Find(".card-body .alert-info[role='status']").TextContent);
            Assert.NotNull(cut.Find(".card.tp-table-card > .card-header"));
            Assert.False(cut.Find(".card-header button").HasAttribute("disabled"));
            Assert.Equal("/inbox/drafts", cut.Find(".card-header a").GetAttribute("href"));
            Assert.Empty(cut.FindAll("table"));
        });
    }

    [Fact]
    public void OnlyMessagesThatDidNotYieldItemsOfferReprocessing()
    {
        var parsed = new InboxEmailDto(Guid.NewGuid(), "traveler@contoso.com", "Flight confirmation", DateTimeOffset.UtcNow, ParseStatus.Parsed);
        var failed = new InboxEmailDto(Guid.NewGuid(), "traveler@contoso.com", "Hotel booking", DateTimeOffset.UtcNow, ParseStatus.Failed);
        var client = new StubInboxHistoryApiClient([parsed, failed]);
        Services.AddSingleton<IInboxHistoryApiClient>(client);

        var cut = Render<InboxHistory>();
        cut.WaitForAssertion(() => Assert.Contains("Hotel booking", cut.Markup, StringComparison.Ordinal));

        var reprocessButtons = cut.FindAll("button").Where(b => b.TextContent.Contains("Re-process", StringComparison.Ordinal)).ToList();
        Assert.Single(reprocessButtons);

        reprocessButtons[0].Click();
        cut.WaitForAssertion(() => Assert.Equal(failed.InboxEmailId, Assert.Single(client.Reprocessed)));
    }

    [Fact]
    public void RefreshingInboxHistoryRefetchesFromTheApi()
    {
        var parsed = new InboxEmailDto(Guid.NewGuid(), "traveler@contoso.com", "Flight confirmation", DateTimeOffset.UtcNow, ParseStatus.Parsed);
        var client = new StubInboxHistoryApiClient([parsed]);
        Services.AddSingleton<IInboxHistoryApiClient>(client);

        var cut = Render<InboxHistory>();
        cut.WaitForAssertion(() => Assert.Equal(1, client.Fetches));

        cut.FindAll("button").Single(b => b.TextContent.Contains("Refresh", StringComparison.Ordinal)).Click();

        cut.WaitForAssertion(() => Assert.Equal(2, client.Fetches));
    }

    [Fact]
    public void RefreshingPendingDraftsRefetchesFromTheApi()
    {
        var client = new StubEmailIngestionApiClient([Draft(Guid.NewGuid(), Guid.NewGuid(), new DateTime(2026, 8, 12, 9, 30, 0))]);
        Services.AddSingleton<IEmailIngestionApiClient>(client);

        var cut = Render<InboxDrafts>();
        cut.WaitForAssertion(() => Assert.Equal(1, client.Fetches));

        cut.FindAll("button").Single(b => b.TextContent.Contains("Refresh", StringComparison.Ordinal)).Click();

        cut.WaitForAssertion(() => Assert.Equal(2, client.Fetches));
    }

    private sealed class StubInboxHistoryApiClient(IReadOnlyList<InboxEmailDto> items) : IInboxHistoryApiClient
    {
        public List<Guid> Reprocessed { get; } = [];

        public int Fetches { get; private set; }

        public Task<IReadOnlyList<InboxEmailDto>> GetHistoryAsync(CancellationToken ct = default)
        {
            Fetches++;
            return Task.FromResult(items);
        }

        public Task<bool> ReprocessEmailAsync(Guid inboxEmailId, CancellationToken ct = default)
        {
            Reprocessed.Add(inboxEmailId);
            return Task.FromResult(true);
        }
    }
}
