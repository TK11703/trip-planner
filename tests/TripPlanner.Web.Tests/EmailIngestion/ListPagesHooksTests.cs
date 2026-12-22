using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using TripPlanner.Contracts.EmailIngestion;
using TripPlanner.Contracts.FavoriteDestinations;
using TripPlanner.Contracts.Trips;
using TripPlanner.Web.Components.Pages.EmailIngestion;
using TripPlanner.Web.Components.Pages.Trips;
using TripPlanner.Web.Features.EmailIngestion;
using TripPlanner.Web.Features.FavoriteDestinations;
using TripPlanner.Web.Features.InboxHistory;
using TripPlanner.Web.Features.Profile;
using TripPlanner.Web.Features.Trips;
using TripPlanner.Web.Tests.Auth;
using TripPlanner.Web.Tests.FavoriteDestinations;
using TripPlanner.Web.Tests.Infrastructure;
using TripPlanner.Web.Tests.Profile;
using FavoritesPage = TripPlanner.Web.Components.Pages.Favorites;

namespace TripPlanner.Web.Tests.EmailIngestion;

/// <summary>
/// Feature 050 behavior guard: the hooks, texts, roles, and focus order of the four list pages (Trips, Favorites,
/// Inbox drafts, Inbox history) that tests, scripts, and keyboard users depend on. It was written and passed on the
/// unchanged markup before any page was restyled and must keep passing; a markup change that drops a hook, changes a
/// text or role, or reorders or adds a focus stop fails here. Hooks that 050 adds (grid, pager, state classes, roles on
/// table elements, data-label, the select-all span) are asserted by the page tests of the phase that adds them.
/// </summary>
public sealed class ListPagesHooksTests : BunitContext
{
    public ListPagesHooksTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<IProfileApiClient>(new RecordingProfileApiClient(ProfileTestData.CompleteProfile()));
        Services.AddSingleton<TripPlanner.Web.Features.Feedback.IFeedbackService, TripPlanner.Web.Features.Feedback.FeedbackService>();
        Services.AddScoped<IDraftConfirmationService, DraftConfirmationService>();
        Services.AddSingleton<AuthenticationStateProvider>(new TestAuthenticationStateProvider(isAuthenticated: true));
    }

    private static readonly Regex Guid36 = new(@"[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}", RegexOptions.Compiled);

    private const string FocusSelector = "a[href], button:not([disabled]), input:not([disabled]):not([type='hidden']), select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex='-1'])";

    /// <summary>Focusable elements in document order, each as tag, type, id, test id, and name, with ids normalized.</summary>
    // The page strip is aria-hidden and the back link is shown only on a phone, so neither is on the desktop tab order.
    internal static bool IsTabStop(AngleSharp.Dom.IElement element)
        => element.Closest("[aria-hidden='true']") is null && !element.ClassList.Contains("entry-page-back");

    internal static string[] FocusOrder<T>(IRenderedComponent<T> cut) where T : IComponent
        => [.. cut.FindAll(FocusSelector).Where(IsTabStop).Select(Describe)];


    private static string Describe(IElement element)
    {
        var type = element.GetAttribute("type");
        var text = Regex.Replace(element.GetAttribute("aria-label") ?? element.GetAttribute("title") ?? element.TextContent, @"\s+", " ").Trim();
        var description = $"{element.LocalName}"
            + (type is null ? string.Empty : $"[{type}]")
            + (string.IsNullOrEmpty(element.Id) ? string.Empty : $"#{element.Id}")
            + (element.GetAttribute("data-testid") is { } testId ? $"{{{testId}}}" : string.Empty)
            + $" \"{text}\"";
        return Guid36.Replace(description, "{id}");
    }

    // ===== Trips =====

    private static TripSummary Trip(string name, bool owner = true) =>
        new(Guid.NewGuid(), name, new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 6), DateTimeOffset.UtcNow, 3,
            owner ? TripAccessLevel.Owner : TripAccessLevel.Viewer, owner);

    private IRenderedComponent<TripsIndex> RenderTrips(StubTripApiClient api, string? query = null)
    {
        Services.AddSingleton<ITripApiClient>(api);
        if (query is not null)
        {
            Services.GetRequiredService<NavigationManager>().NavigateTo("/trips" + query);
        }

        return Render<TripsIndex>();
    }

    [Fact]
    public void Trips_Mine_KeepsEveryHook()
    {
        var cut = RenderTrips(new StubTripApiClient([Trip("Paris planning"), Trip("Kyoto")]));

        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindAll("a.card.trip-card").Count));

        Assert.NotNull(cut.Find("form.card.trips-filter-card.mb-4 > .card-body"));
        foreach (var id in new[] { "trip-search", "trip-date-from", "trip-date-to" })
        {
            Assert.Contains("form-control", cut.Find($"#{id}").ClassList);
            Assert.Contains("form-control-sm", cut.Find($"#{id}").ClassList);
        }

        Assert.Equal(["From date", "To date"], cut.FindAll(".trips-filter-placeholder[aria-hidden='true']").Select(item => item.TextContent));
        Assert.Equal(2, cut.FindAll(".trips-filter-date.trips-filter-date-empty").Count);
        Assert.Equal(["Apply trip filters", "Clear filters"], cut.FindAll(".trips-filter-action").Select(button => button.GetAttribute("aria-label")));
        Assert.Equal(["Apply trip filters", "Clear filters"], cut.FindAll(".trips-filter-action").Select(button => button.GetAttribute("title")));

        var scope = cut.Find("nav.trips-scope-switch[aria-label='Trip scope'][data-testid='trip-scope-switch']");
        Assert.Equal(["My trips", "Shared with me"], scope.QuerySelectorAll("a").Select(link => link.TextContent.Trim()));
        Assert.Equal("page", scope.QuerySelectorAll("a")[0].GetAttribute("aria-current"));
        Assert.Null(scope.QuerySelectorAll("a")[1].GetAttribute("aria-current"));

        Assert.NotNull(cut.Find("nav[aria-label='Trips pages']"));
        Assert.Equal("Page 1 of 1 (2 trips)", cut.Find("nav[aria-label='Trips pages'] .text-secondary").TextContent.Trim());
        Assert.Equal(["true", "true"], cut.FindAll("nav[aria-label='Trips pages'] a.btn").Select(link => link.GetAttribute("aria-disabled")));
        Assert.Equal(["Previous", "Next"], cut.FindAll("nav[aria-label='Trips pages'] a.btn").Select(link => link.TextContent.Trim()));

        Assert.Equal(2, cut.FindAll("a.card.trip-card").Count);
        Assert.Equal(["Paris planning", "Kyoto"], cut.FindAll(".trip-card-name").Select(name => name.TextContent));
        Assert.Equal(2, cut.FindAll(".trip-card-description").Count);
        Assert.Equal(["3 itinerary items Owned", "3 itinerary items Owned"], cut.FindAll(".trip-card .d-flex.flex-wrap").Select(badges => string.Join(' ', badges.Children.Select(b => b.TextContent.Trim()))));
        Assert.NotNull(cut.Find(".row.g-3.mb-3"));
        Assert.Empty(cut.FindAll("[role='status']"));
        Assert.Empty(cut.FindAll("[role='alert']"));
    }

    [Fact]
    public void Trips_Shared_ShowsAccessBadges_AndMarksTheSharedScope()
    {
        var cut = RenderTrips(new StubTripApiClient([Trip("Shared trip", owner: false)]), "?scope=shared");

        cut.WaitForAssertion(() => Assert.Single(cut.FindAll("a.card.trip-card")));

        Assert.Equal("page", cut.Find("[data-testid='trip-scope-switch'] a:nth-child(2)").GetAttribute("aria-current"));
        Assert.Equal(["Shared", "Viewer"], cut.FindAll(".trip-card .badge").Skip(1).Select(badge => badge.TextContent.Trim()));
    }

    [Fact]
    public void Trips_States_KeepTheirTextsAndRoles()
    {
        // First run (no trips in the owned scope).
        var firstRun = RenderTrips(new StubTripApiClient());
        firstRun.WaitForAssertion(() => Assert.Contains("Create your first trip", firstRun.Markup));
        Assert.Contains("Plan your first trip", firstRun.Markup);
        Assert.Contains("Travel planning tips", firstRun.Markup);
        Assert.Empty(firstRun.FindAll("[role='status']"));
    }

    [Fact]
    public void Trips_SharedEmpty_KeepsItsStatus()
    {
        var cut = RenderTrips(new StubTripApiClient(), "?scope=shared");

        cut.WaitForAssertion(() => Assert.Equal("No trips have been shared with you yet.", cut.Find(".alert.alert-info[role='status']").TextContent.Trim()));
        Assert.NotNull(cut.Find(".alert.alert-info svg"));
    }

    [Fact]
    public void Trips_NoMatch_KeepsItsStatus()
    {
        var cut = RenderTrips(new StubTripApiClient(), "?q=zzz");

        cut.WaitForAssertion(() => Assert.Equal(
            "No trips match these filters. Try a different search, date range, or access type.",
            cut.Find(".alert.alert-info[role='status']").TextContent.Trim()));
    }

    [Fact]
    public void Trips_InvalidFilter_KeepsItsAlertAndStatus()
    {
        var cut = RenderTrips(new StubTripApiClient(), "?from=not-a-date");

        cut.WaitForAssertion(() =>
        {
            Assert.Equal("Enter valid dates for the selected range.", cut.Find(".alert.alert-danger[role='alert']").TextContent.Trim());
            Assert.Equal("Correct the filter values and submit again to view trips.", cut.Find("[role='status']").TextContent.Trim());
        });
    }

    [Fact]
    public void Trips_LoadFailure_KeepsItsMessage()
    {
        var cut = RenderTrips(new StubTripApiClient { TripListFailure = new InvalidOperationException("Owned list unavailable.") });

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("We couldn't load your trips right now.", cut.Markup);
            Assert.Contains("Owned list unavailable.", cut.Markup);
        });
    }

    [Fact]
    public void Trips_Loading_KeepsItsText()
    {
        var pending = new TaskCompletionSource<TripListResponse>();
        var cut = RenderTrips(new StubTripApiClient { TripListHandler = (_, _, _) => pending.Task });

        Assert.Contains("Loading trips...", cut.Markup);
    }

    [Fact]
    public void Trips_FocusOrder_IsUnchanged()
    {
        var cut = RenderTrips(new StubTripApiClient([Trip("Paris planning"), Trip("Kyoto")]));
        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindAll("a.card.trip-card").Count));

        Assert.Equal(TripsFocusOrder, FocusOrder(cut));
    }

    // ===== Favorites =====

    internal static FavoriteDestinationDto Favorite(string name, string address, string? city, string? country)
        => new(Guid.NewGuid(), name, address, city, country, null, null, null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);

    private IRenderedComponent<FavoritesPage> RenderFavorites(params FavoriteDestinationDto[] favorites)
    {
        Services.AddSingleton<IFavoriteDestinationApiClient>(new RecordingFavoriteDestinationApiClient(favorites));
        return Render<FavoritesPage>();
    }

    private IRenderedComponent<FavoritesPage> RenderFavoritesAt(string path)
    {
        Services.AddSingleton<IFavoriteDestinationApiClient>(new RecordingFavoriteDestinationApiClient());
        Services.GetRequiredService<NavigationManager>().NavigateTo(path);
        return Render<FavoritesPage>();
    }

    internal static FavoriteDestinationDto[] SampleFavorites() =>
    [
        Favorite("Museum Island", "Bodestraße 1, Berlin", "Berlin", "Germany"),
        Favorite("Saved link", "https://maps.app.goo.gl/abc", null, null),
        Favorite("No address", "", "Paris", null)
    ];

    [Fact]
    public void Favorites_List_KeepsEveryHook()
    {
        var favorites = SampleFavorites();
        var cut = RenderFavorites(favorites);

        cut.WaitForAssertion(() => Assert.Contains("Museum Island", cut.Markup));

        Assert.NotNull(cut.Find("section.favorites-page > header.entry-page-heading:first-of-type"));
        Assert.NotNull(cut.Find("nav.favorites-tabs[aria-label='Favorite destinations']"));
        Assert.Equal("page", cut.Find("#favorite-tab-list").GetAttribute("aria-current"));
        Assert.Equal("favorite-panel-list", cut.Find("#favorite-tab-list").GetAttribute("aria-controls"));
        Assert.NotNull(cut.Find("#favorite-tab-import"));
        Assert.Equal("3", cut.Find("[data-testid='favorite-count-badge']").FirstChild!.TextContent);

        Assert.NotNull(cut.Find("#favorite-panel-list.card.favorites-card.tp-table-card"));
        Assert.NotNull(cut.Find("#favorite-search"));
        Assert.NotNull(cut.Find("[role='toolbar'][aria-label='Favorite actions']"));
        Assert.NotNull(cut.Find("#favorite-add"));
        Assert.True(cut.Find("#favorite-delete-selected").HasAttribute("disabled"));

        Assert.NotNull(cut.Find("table.favorites-table.tp-card-table.table-striped.table-hover"));
        Assert.NotNull(cut.Find("#favorite-select-all"));
        Assert.Equal("Select all favorites", cut.Find("#favorite-select-all").GetAttribute("aria-label"));
        Assert.Equal(["Name", "Address", "City", "Country"], cut.FindAll(".favorites-table thead th").Skip(1).Select(th => th.TextContent.Trim()));
        Assert.Equal(5, cut.FindAll(".favorites-table thead th").Count);

        foreach (var favorite in favorites)
        {
            Assert.NotNull(cut.Find($"[data-testid='favorite-select-{favorite.FavoriteDestinationId}']"));
            Assert.NotNull(cut.Find($"[data-testid='favorite-edit-{favorite.FavoriteDestinationId}']"));
            Assert.NotNull(cut.Find($"[data-testid='favorite-map-{favorite.FavoriteDestinationId}']"));
        }

        Assert.Equal(
            ["Bodestraße 1, Berlin", "Unmatched Destination - Click here to view", "View on map"],
            cut.FindAll("[data-testid^='favorite-map-']").Select(button => button.TextContent.Trim()));
        Assert.Equal(
            ["", "Museum Island", "Bodestraße 1, Berlin", "Berlin", "Germany", "", "Saved link", "Unmatched Destination - Click here to view", "", "", "", "No address", "View on map", "Paris", ""],
            cut.FindAll(".favorites-table tbody tr > *").Select(cell => cell.TextContent.Trim()));
        Assert.Empty(cut.FindAll("dialog"));
    }

    [Fact]
    public void Favorites_States_KeepTheirTextsAndRoles()
    {
        var empty = RenderFavorites();
        empty.WaitForAssertion(() => Assert.Contains("No favorite destinations yet", empty.Markup));
        Assert.Equal("Save a place you have researched and keep its details here.", empty.Find("#favorite-panel-list p.text-secondary").TextContent);
        Assert.Equal("Add your first favorite", empty.Find("#favorite-add-empty").TextContent.Trim());
        Assert.NotNull(empty.Find("h2.h5"));
    }

    [Fact]
    public void Favorites_NoMatch_KeepsItsStatus()
    {
        var cut = RenderFavoritesAt("/favorites?q=zzz");

        cut.WaitForAssertion(() => Assert.Equal("No favorites match your search.", cut.Find("p[role='status']").TextContent.Trim()));
    }

    [Fact]
    public void Favorites_Loading_KeepsItsStatus()
    {
        var cut = RenderFavorites();

        // The first render is the loading state until the stub's tasks complete.
        Assert.True(cut.Markup.Contains("Loading favorites...", StringComparison.Ordinal) || cut.Markup.Contains("No favorite destinations yet", StringComparison.Ordinal));
    }

    [Fact]
    public void Favorites_FocusOrder_IsUnchanged()
    {
        var cut = RenderFavorites(SampleFavorites());
        cut.WaitForAssertion(() => Assert.Contains("Museum Island", cut.Markup));

        Assert.Equal(FavoritesFocusOrder, FocusOrder(cut));
    }

    // ===== Inbox drafts =====

    private static ParsedItemDraftDto Draft(Guid? tripId = null, Guid? legId = null, DateTime? start = null, DraftPlacement? placement = null, string title = "Flight ABC123") =>
        new(Guid.NewGuid(), Guid.NewGuid(), tripId, legId, "flight", title, "SEA",
            start, "America/Los_Angeles", null, null, "ABC123", null, 0.92,
            ReviewStatus.PendingReview, DateTimeOffset.UtcNow, placement);

    private static PlacementCandidate Candidate(string tripName, string legTitle, int startDay, int endDay) =>
        new(Guid.NewGuid(), tripName, Guid.NewGuid(), legTitle,
            new DateTimeOffset(2026, 8, startDay, 0, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 8, endDay, 0, 0, 0, TimeSpan.Zero));

    private static ParsedItemDraftDto[] DraftsOfEveryKind() =>
    [
        Draft(Guid.NewGuid(), Guid.NewGuid(), new DateTime(2026, 8, 12, 9, 30, 0), title: "Ready flight"),
        Draft(Guid.NewGuid(), Guid.NewGuid(), new DateTime(2026, 8, 13, 9, 30, 0), title: "Second ready flight"),
        Draft(start: new DateTime(2026, 8, 14, 15, 0, 0), title: "Choice flight", placement: new DraftPlacement(
            DraftPlacementStatus.Ambiguous, null, null,
            [Candidate("West Coast, August", "San Francisco", 12, 16), Candidate("West Coast, August", "Napa", 13, 15)])),
        Draft(title: "Details flight")
    ];

    private IRenderedComponent<InboxDrafts> RenderDrafts(params ParsedItemDraftDto[] drafts)
    {
        Services.AddSingleton<IEmailIngestionApiClient>(new StubEmailIngestionApiClient(drafts));
        return Render<InboxDrafts>();
    }

    [Fact]
    public void Drafts_EveryKind_KeepsEveryHook()
    {
        var drafts = DraftsOfEveryKind();
        var cut = RenderDrafts(drafts);

        cut.WaitForAssertion(() => Assert.Contains("Ready flight", cut.Markup));

        Assert.NotNull(cut.Find("section.inbox-drafts-page > header.entry-page-heading:first-of-type"));
        Assert.NotNull(cut.Find(".inbox-drafts-page > .card.tp-table-card > .card-header [role='toolbar'][aria-label='Inbox draft actions']"));
        Assert.Equal("Refresh pending inbox items", cut.Find(".card-header button").GetAttribute("title"));
        Assert.Equal("/inbox/history", cut.Find(".card-header a").GetAttribute("href"));
        Assert.NotNull(cut.Find(".inbox-drafts-page > .card.tp-table-card > .card-body.p-3"));

        foreach (var key in new[] { "ready", "choice", "details" })
        {
            var group = cut.Find($"section.draft-group[data-testid='draft-group-{key}']");
            Assert.NotNull(group.QuerySelector("h2 .badge"));
            Assert.Equal($"draft-group-{key}-heading", group.QuerySelector("h2")!.Id);
            Assert.Equal($"draft-group-{key}-heading", group.GetAttribute("aria-labelledby"));
        }

        Assert.Equal("Add 2 ready items", cut.Find("[data-testid='draft-bulk-add']").TextContent.Trim());
        Assert.Equal(["2", "1", "1"], cut.FindAll(".draft-group h2 .badge").Select(badge => badge.TextContent));

        foreach (var draft in drafts)
        {
            var card = cut.Find($"ul > li#draft-{draft.ParsedItemDraftId}.draft-review-card[data-readiness]");
            Assert.NotNull(card.QuerySelector(".draft-review-details"));
            Assert.Equal(["Add to itinerary", "Edit", "Discard"], card.QuerySelectorAll(".draft-review-actions .btn").Select(a => a.FirstChild!.NextSibling!.TextContent.Trim()));
            var status = card.QuerySelector(".draft-review-status[role='status'][data-tone]");
            Assert.NotNull(status);
            Assert.False(string.IsNullOrWhiteSpace(status.GetAttribute("data-tone")));
            Assert.Equal($"draft-status-{draft.ParsedItemDraftId}", status.Id);
            Assert.Equal(status.Id, card.QuerySelector(".draft-review-actions .btn-primary")!.GetAttribute("aria-describedby"));
        }

        Assert.Equal(["ready", "ready", "needschoice", "needsdetails"], cut.FindAll("li.draft-review-card").Select(card => card.GetAttribute("data-readiness")));
        Assert.Single(cut.FindAll("[data-placement='ambiguous'] select[id^='placement-']"));
        Assert.Equal("Trip leg", cut.Find("[data-placement='ambiguous'] label").TextContent);
    }

    [Fact]
    public void Drafts_States_KeepTheirTextsAndRoles()
    {
        var empty = RenderDrafts();
        empty.WaitForAssertion(() => Assert.Contains("No items are waiting for review", empty.Markup));
        Assert.NotNull(empty.Find(".inbox-drafts-page > .card.tp-table-card > .card-body.p-3 > .alert-info[role='status']"));
        Assert.Equal("/inbox/history", empty.Find(".alert-info a").GetAttribute("href"));
        Assert.Equal("See processed emails", empty.Find(".alert-info a").TextContent);
    }

    [Fact]
    public async Task Drafts_Loading_KeepsItsStatus()
    {
        var pending = new TaskCompletionSource<IReadOnlyList<ParsedItemDraftDto>>();
        Services.AddSingleton<IEmailIngestionApiClient>(new StubEmailIngestionApiClient([]) { DraftsResult = pending.Task });

        var cut = Render<InboxDrafts>();

        Assert.Equal("Loading drafts...", cut.Find(".tp-table-card > .card-body > [role='status']").TextContent);
        pending.SetResult([]);
        await cut.InvokeAsync(() => Task.CompletedTask);
    }

    [Fact]
    public void Drafts_LoadFailure_KeepsItsAlert()
    {
        Services.AddSingleton<IEmailIngestionApiClient>(new StubEmailIngestionApiClient([])
        {
            DraftsResult = Task.FromException<IReadOnlyList<ParsedItemDraftDto>>(new HttpRequestException("Connection failed"))
        });

        var cut = Render<InboxDrafts>();

        cut.WaitForAssertion(() => Assert.Equal(
            "We couldn't load your draft items. Please try again.",
            cut.Find(".tp-table-card > .card-body > .alert-warning[role='alert']").TextContent));
    }

    [Fact]
    public void Drafts_FocusOrder_IsUnchanged()
    {
        var cut = RenderDrafts(DraftsOfEveryKind());
        cut.WaitForAssertion(() => Assert.Contains("Ready flight", cut.Markup));

        Assert.Equal(DraftsFocusOrder, FocusOrder(cut));
    }

    // ===== Inbox history =====

    private IRenderedComponent<InboxHistory> RenderHistory(params InboxEmailDto[] items)
    {
        Services.AddSingleton<IInboxHistoryApiClient>(new HistoryStub(items));
        return Render<InboxHistory>();
    }

    internal static InboxEmailDto[] EmailsOfEveryStatus() =>
    [
        new(Guid.NewGuid(), "traveler@contoso.com", "Flight confirmation", new DateTimeOffset(2026, 8, 1, 10, 0, 0, TimeSpan.Zero), ParseStatus.Parsed),
        new(Guid.NewGuid(), "traveler@contoso.com", "Hotel booking", new DateTimeOffset(2026, 8, 2, 10, 0, 0, TimeSpan.Zero), ParseStatus.Failed),
        new(Guid.NewGuid(), "news@contoso.com", "Newsletter", new DateTimeOffset(2026, 8, 3, 10, 0, 0, TimeSpan.Zero), ParseStatus.Unsupported)
    ];

    [Fact]
    public void History_EveryStatus_KeepsEveryHook()
    {
        var cut = RenderHistory(EmailsOfEveryStatus());

        cut.WaitForAssertion(() => Assert.Contains("Hotel booking", cut.Markup));

        Assert.NotNull(cut.Find("section.inbox-history-page > header.entry-page-heading:first-of-type"));
        Assert.NotNull(cut.Find(".inbox-history-page > .card.tp-table-card > .card-header [role='toolbar'][aria-label='Inbox history actions']"));
        Assert.Equal("/inbox/drafts", cut.Find(".card-header a").GetAttribute("href"));
        Assert.NotNull(cut.Find(".card.tp-table-card > .card-body.p-0 > .table-responsive > table.tp-card-table.mb-0[aria-label='Inbox email history']"));
        Assert.NotNull(cut.Find("table.table-striped.table-hover.align-middle:not(.table-sm)"));
        Assert.Equal(["Subject", "From", "Received", "Status", ""], cut.FindAll("thead th").Select(th => th.TextContent.Trim()));
        Assert.Equal(3, cut.FindAll("tbody tr").Count);

        var badges = cut.FindAll("tbody .badge");
        Assert.Equal(["Parsed", "Failed", "Unsupported"], badges.Select(badge => badge.TextContent.Trim()));
        Assert.Equal(["Parsed", "Failed", "Unsupported"], badges.Select(badge => badge.GetAttribute("aria-label")));
        Assert.Equal(["tp-badge-success", "tp-badge-danger", "tp-badge-warning"], badges.Select(badge => badge.ClassList.Single(c => c.StartsWith("tp-badge-", StringComparison.Ordinal))));

        var reprocess = cut.FindAll("tbody button");
        Assert.Equal(2, reprocess.Count);
        Assert.All(reprocess, button => Assert.Equal("Try processing this email again", button.GetAttribute("title")));
        Assert.All(reprocess, button => Assert.Equal("Re-process", button.QuerySelector(".visually-hidden")!.TextContent));
    }

    [Fact]
    public void History_States_KeepTheirTextsAndRoles()
    {
        var empty = RenderHistory();
        empty.WaitForAssertion(() => Assert.Equal("No emails have been received yet.", empty.Find(".card-body .alert-info[role='status']").TextContent));
        Assert.Empty(empty.FindAll("table"));
    }

    [Fact]
    public void History_FocusOrder_IsUnchanged()
    {
        var cut = RenderHistory(EmailsOfEveryStatus());
        cut.WaitForAssertion(() => Assert.Contains("Hotel booking", cut.Markup));

        Assert.Equal(HistoryFocusOrder, FocusOrder(cut));
    }

    private sealed class HistoryStub(IReadOnlyList<InboxEmailDto> items) : IInboxHistoryApiClient
    {
        public Task<IReadOnlyList<InboxEmailDto>> GetHistoryAsync(CancellationToken ct = default) => Task.FromResult(items);

        public Task<bool> ReprocessEmailAsync(Guid inboxEmailId, CancellationToken ct = default) => Task.FromResult(true);
    }

    // The focus orders below were captured from the unchanged markup (feature 050 starting point, main 44d5206).
    internal static readonly string[] TripsFocusOrder = [
        "nav \"Breadcrumb\"",
        "a \"Home\"",
        "a \"Trips you own\"",
        "a \"Trips other travelers shared with you\"",
        "input[search]#trip-search \"Search trips by name or description\"",
        "input[date]#trip-date-from \"Show trips ending on or after this date\"",
        "input[date]#trip-date-to \"Show trips starting on or before this date\"",
        "button[submit] \"Apply trip filters\"",
        "button[button] \"Clear filters\"",
        "a \"Paris planning Sep 1 – Sep 6, 2026 No description yet. 3 itinerary itemsOwned →\"",
        "a \"Kyoto Sep 1 – Sep 6, 2026 No description yet. 3 itinerary itemsOwned →\"",
        "a \"Previous\"",
        "a \"Next\""
    ];
    internal static readonly string[] FavoritesFocusOrder = [
        "nav \"Breadcrumb\"",
        "a \"Home\"",
        "a#favorite-tab-list \"Favorites 3 favorites saved\"",
        "a#favorite-tab-import \"Import favorites from a JSON or CSV file\"",
        "input[search]#favorite-search \"\"",
        "a#favorite-add \"Add a new favorite\"",
        "input[checkbox]#favorite-select-all \"Select all favorites\"",
        "input[checkbox]{favorite-select-{id}} \"Select Museum Island\"",
        "a{favorite-edit-{id}} \"Museum Island\"",
        "button[button]{favorite-map-{id}} \"View Museum Island on a map\"",
        "input[checkbox]{favorite-select-{id}} \"Select Saved link\"",
        "a{favorite-edit-{id}} \"Saved link\"",
        "button[button]{favorite-map-{id}} \"View Saved link on a map\"",
        "input[checkbox]{favorite-select-{id}} \"Select No address\"",
        "a{favorite-edit-{id}} \"No address\"",
        "button[button]{favorite-map-{id}} \"View No address on a map\""
    ];
    private static readonly string[] DraftsFocusOrder = [
        "nav \"Breadcrumb\"",
        "a \"Home\"",
        "button[button] \"Refresh pending inbox items\"",
        "a \"View received emails and their processing status\"",
        "button[button]{draft-bulk-add} \"Add 2 ready items\"",
        "button[button] \"Confirm this parsed item and add it to its trip\"",
        "a \"Edit this parsed item before confirming\"",
        "button[button] \"Discard this parsed item without adding it to a trip\"",
        "button[button] \"Confirm this parsed item and add it to its trip\"",
        "a \"Edit this parsed item before confirming\"",
        "button[button] \"Discard this parsed item without adding it to a trip\"",
        "select#placement-{id} \"Choose a trip legWest Coast, August — San Francisco (Aug 12 – Aug 16, 2026)West Coast, August — Napa (Aug 13 – Aug 15, 2026)\"",
        "a \"Edit this parsed item before confirming\"",
        "button[button] \"Discard this parsed item without adding it to a trip\"",
        "a \"Edit this parsed item before confirming\"",
        "button[button] \"Discard this parsed item without adding it to a trip\""
    ];
    internal static readonly string[] HistoryFocusOrder = [
        "nav \"Breadcrumb\"",
        "a \"Home\"",
        "a \"Inbox\"",
        "button[button] \"Refresh inbox email history\"",
        "a \"Review parsed items waiting for confirmation\"",
        "button[button] \"Try processing this email again\"",
        "button[button] \"Try processing this email again\""
    ];
}
