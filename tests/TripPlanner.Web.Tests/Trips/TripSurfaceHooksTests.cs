using AngleSharp.Dom;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using TripPlanner.Contracts.Timeline;
using TripPlanner.Contracts.Trips;
using TripPlanner.Web.Components.Pages.Trips;
using TripPlanner.Web.Components.Timeline;
using TripPlanner.Web.Features.Timezones;
using TripPlanner.Web.Features.Trips;
using TripPlanner.Web.Tests.EmailIngestion;
using TripPlanner.Web.Tests.Infrastructure;
using TripPlanner.Web.Tests.Timeline;
using TripPlanner.Web.Tests.TripItems;
using Xunit;

namespace TripPlanner.Web.Tests.Trips;

/// <summary>
/// Feature 049 guard: the trip surfaces are restyled, not rebuilt. Every id, test id, data attribute, accessible
/// name, landmark, class that scripts or tests read, and the order of focusable controls must survive.
/// </summary>
public class TripSurfaceHooksTests : BunitContext
{
    private const string FocusableSelector = "a[href], button:not([disabled]), input:not([type='hidden']), select, textarea, [tabindex]:not([tabindex='-1'])";

    private bool _servicesConfigured;

    public TripSurfaceHooksTests()
    {
        Services.AddSingleton<TripPlanner.Web.Features.Feedback.IFeedbackService, TripPlanner.Web.Features.Feedback.FeedbackService>();
        Services.AddSingleton<TripPlanner.Web.Features.Profile.IProfileApiClient>(new TripPlanner.Web.Tests.Profile.RecordingProfileApiClient(TripPlanner.Web.Tests.Profile.ProfileTestData.CompleteProfile()));
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private IRenderedComponent<TripDetails> RenderDetails(string? view, string tab, TripMapResponse? map = null)
    {
        var trip = TripFixtures.Representative();
        var api = new StubTripApiClient();
        api.Details[trip.TripId] = trip;
        if (map is not null)
        {
            api.MapResponse = map;
        }

        if (!_servicesConfigured)
        {
            Services.AddSingleton<ITripApiClient>(api);
            Services.AddSingleton<TripPlanner.Web.Features.TripUpdates.ITripUpdatesApiClient>(new StubTripUpdatesApiClient());
            Services.AddSingleton<ITimezoneOptionsProvider>(new TimezoneOptionsProvider());
            Services.AddSingleton<TripPlanner.Web.Features.Maps.IMapPreferenceProvider>(new StubMapPreferenceProvider());
            _servicesConfigured = true;
        }

        var query = view is null ? $"?tab={tab}" : $"?view={view}&tab={tab}";
        Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>().NavigateTo($"/trips/{trip.TripId:D}{query}");
        return Render<TripDetails>(parameters => parameters.Add(component => component.TripId, trip.TripId));
    }

    private static string Descriptor(IElement element)
    {
        var label = element.GetAttribute("aria-label")
            ?? element.GetAttribute("data-testid")
            ?? string.Join(' ', element.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (label.Length > 40)
        {
            label = label[..40];
        }

        return $"{element.TagName.ToLowerInvariant()}:{label}";
    }

    private static string[] FocusOrder(IElement root) => root.QuerySelectorAll(FocusableSelector).Where(ListPagesHooksTests.IsTabStop).Select(Descriptor).ToArray();

    private static string[] FocusOrder(IRenderedComponent<TripDetails> cut) => cut.FindAll(FocusableSelector).Where(ListPagesHooksTests.IsTabStop).Select(Descriptor).ToArray();

    private static void AssertIds(IRenderedComponent<TripDetails> cut, params string[] ids) =>
        AssertIdsCore(id => cut.FindAll($"[id='{id}']").Count, ids);

    private static void AssertIds(IRenderedComponent<TripTimeline> cut, params string[] ids) =>
        AssertIdsCore(id => cut.FindAll($"[id='{id}']").Count, ids);

    private static void AssertIdsCore(Func<string, int> count, string[] ids)
    {
        foreach (var id in ids)
        {
            Assert.True(count(id) > 0, $"Missing id {id}.");
        }
    }

    [Fact]
    public void Overview_KeepsItsLandmarksIdsTestIdsAndFocusOrder()
    {
        var cut = RenderDetails(view: null, tab: "overview");
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".trip-overview")));

        Assert.NotNull(cut.Find("nav.trip-detail-tabs[aria-label='Trip sections']"));
        Assert.Equal(["Overview", "Itinerary", "Map"], cut.FindAll("[aria-label='Trip sections'] a").Select(a => a.TextContent));
        Assert.Equal("Overview", cut.Find("[aria-label='Trip sections'] [aria-current='page']").TextContent);
        Assert.NotNull(cut.Find("section.trip-overview[aria-label='Trip overview']"));
        Assert.NotNull(cut.Find(".trip-summary-card .trip-travel-dates"));
        Assert.NotNull(cut.Find(".trip-summary-card .trip-header-actions.entry-page-actions"));
        Assert.NotNull(cut.Find("[data-testid='trip-add-menu']"));
        Assert.NotNull(cut.Find("[data-testid='trip-more-menu']"));
        Assert.NotNull(cut.Find(".trip-legs-card .trip-leg-list"));
        Assert.NotNull(cut.Find(".trip-updates-card"));
        AssertIds(cut, $"leg-{TripFixtures.ArrivalLegId}", $"leg-{TripFixtures.EmptyLegId}", $"leg-{TripFixtures.DepartureLegId}");
        Assert.NotEmpty(cut.FindAll($"[data-tp-edit='leg:{TripFixtures.ArrivalLegId}']"));
        Assert.NotEmpty(cut.FindAll("[data-tp-edit='leg:new']"));
        Assert.NotEmpty(cut.FindAll("[data-tp-edit='item:new']"));

        Assert.Equal(ExpectedOverviewFocusOrder, FocusOrder(cut));
    }

    [Fact]
    public void ItineraryTable_KeepsItsLandmarksIdsDataLabelsTestIdsAndFocusOrder()
    {
        var cut = RenderDetails("table", "details");
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("table.tp-itinerary-table")));

        Assert.NotNull(cut.Find("section[aria-label='Trip details']"));
        Assert.NotNull(cut.Find("[aria-label='Itinerary view']"));
        var region = cut.Find(".tp-itinerary-table-region.tp-itinerary-grouped");
        Assert.Equal("region", region.GetAttribute("role"));
        Assert.Equal("Itinerary table", region.GetAttribute("aria-label"));
        Assert.Equal("0", region.GetAttribute("tabindex"));
        Assert.Equal(["Title", "Location", "Start", "End", "Confirmation", "Cost"],
            cut.FindAll("thead th").Take(6).Select(th => th.TextContent));
        Assert.Equal(["Title", "Location", "Start", "End", "Confirmation", "Cost"],
            cut.Find($"#item-{TripFixtures.DinnerItemId}").QuerySelectorAll("td").Select(td => td.GetAttribute("data-label")));
        Assert.NotEmpty(cut.FindAll(".tp-itinerary-item"));
        AssertIds(cut,
            $"tp-table-edit-leg-{TripFixtures.ArrivalLegId}",
            $"tp-table-edit-item-{TripFixtures.WalkItemId}",
            $"tp-table-add-item-{TripFixtures.ArrivalLegId}",
            $"leg-{TripFixtures.ArrivalLegId}",
            $"item-{TripFixtures.WalkItemId}",
            $"item-{TripFixtures.DinnerItemId}",
            "unassigned-items");
        Assert.NotEmpty(cut.FindAll($"[data-tp-edit='item:{TripFixtures.WalkItemId}']"));
        Assert.NotEmpty(cut.FindAll($"[data-tp-edit='leg:{TripFixtures.ArrivalLegId}']"));
        Assert.NotEmpty(cut.FindAll($"[aria-label='Edit item Walk']"));
        Assert.NotEmpty(cut.FindAll($"[aria-label='Add item to Arrival']"));
        Assert.NotEmpty(cut.FindAll($"[aria-label='Edit leg Arrival']"));
        Assert.NotEmpty(cut.FindAll("[data-testid='unassigned-list']"));
        Assert.NotEmpty(cut.FindAll("[data-testid='unassigned-item']"));
        Assert.NotEmpty(cut.FindAll("[data-testid='unassigned-leg-select'], [data-testid='unassigned-no-leg']"));
        Assert.NotEmpty(cut.FindAll("[id^='leg-items-']"));

        Assert.Equal(ExpectedTableFocusOrder, FocusOrder(cut));
    }

    [Fact]
    public void TimelineToolbar_KeepsItsNamedControls()
    {
        var cut = RenderDetails("timeline", "details");
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("[aria-label='Step timeline by day']")));

        Assert.NotNull(cut.Find("[aria-label='Itinerary view']"));
        Assert.NotNull(cut.Find("[aria-label='Step timeline by day'] [aria-label='Go to previous day']"));
        Assert.NotNull(cut.Find("[aria-label='Step timeline by day'] [aria-label='Go to next day']"));
        Assert.NotEmpty(cut.FindAll("[aria-label='Jump to date in the trip']"));
        Assert.Equal("Timeline", cut.Find("[aria-label='Itinerary view'] [aria-current='page']").TextContent);
    }

    [Fact]
    public void ItineraryTimeline_KeepsItsClassesIdsDataAttributesAndFocusOrder()
    {
        var legId = Guid.Parse("21000000-0000-0000-0000-000000000001");
        var secondLegId = Guid.Parse("21000000-0000-0000-0000-000000000002");
        var inside = TimelineItemOf(Guid.Parse("31000000-0000-0000-0000-000000000001"), legId, "Museum", "blue", false);
        var outside = TimelineItemOf(Guid.Parse("31000000-0000-0000-0000-000000000002"), legId, "Early start", "orange", true);
        var other = TimelineItemOf(Guid.Parse("31000000-0000-0000-0000-000000000003"), secondLegId, "Dinner", "green", false);
        var loose = TimelineItemOf(Guid.Parse("31000000-0000-0000-0000-000000000004"), Guid.Empty, "Unplaced", "slate", false);
        var legs = new[]
        {
            new TimelineLeg(legId, "Paris", null, null, new DateTime(2026, 9, 1, 8, 0, 0), "UTC", "UTC", new DateTime(2026, 9, 2, 8, 0, 0), "UTC", "UTC", 0, [inside, outside],
                TransportationMode: "flight", TravelCost: 125m, ConfirmationCode: "ABC123"),
            new TimelineLeg(secondLegId, "Lyon", null, null, new DateTime(2026, 9, 2, 9, 0, 0), "UTC", "UTC", new DateTime(2026, 9, 3, 9, 0, 0), "UTC", "UTC", 1, [other]),
        };
        var response = new TripTimelineResponse(Guid.Parse("11000000-0000-0000-0000-000000000001"), new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 3), 30, legs, [loose]);
        Services.AddSingleton<ITripApiClient>(new NavStubTripApiClient(response));

        var cut = Render<TripTimeline>(parameters => parameters.Add(component => component.TripId, response.TripId));
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".ttl-item")));

        var root = cut.Find(".ttl");
        Assert.Contains("--ttl-slot-w:26px", root.GetAttribute("style"), StringComparison.Ordinal);
        Assert.NotNull(cut.Find(".ttl-scroll"));
        Assert.NotNull(cut.Find(".ttl-grid"));
        Assert.Equal(3, cut.FindAll(".ttl-day").Count);
        Assert.All(cut.FindAll(".ttl-day"), day => Assert.True(day.FirstElementChild!.ClassList.Contains("ttl-day-label")));
        Assert.NotEmpty(cut.FindAll(".ttl-hour"));
        Assert.Equal(3, cut.FindAll(".ttl-lane").Count);
        Assert.Equal(2, cut.FindAll(".ttl-leg-band").Count);
        Assert.NotEmpty(cut.FindAll(".ttl-leg-count"));
        AssertIds(cut, $"leg-{legId}", $"leg-{secondLegId}", "unassigned-items",
            $"item-{inside.TrackedItemId}", $"item-{outside.TrackedItemId}", $"item-{other.TrackedItemId}", $"item-{loose.TrackedItemId}");
        Assert.All(cut.FindAll(".ttl-item"), item =>
        {
            Assert.NotNull(item.QuerySelector(".ttl-item-title"));
            Assert.NotNull(item.QuerySelector(".ttl-item-type-icon"));
            Assert.False(string.IsNullOrWhiteSpace(item.GetAttribute("title")));
        });
        Assert.NotNull(cut.Find($"#item-{outside.TrackedItemId}.is-outside .ttl-item-outside-icon"));
        Assert.Contains("(outside leg range)", cut.Find($"#item-{outside.TrackedItemId} .visually-hidden").TextContent);
        Assert.NotEmpty(cut.FindAll($"[data-tp-edit='leg:{legId}']"));
        Assert.NotEmpty(cut.FindAll($"[data-tp-edit='item:{inside.TrackedItemId}']"));
        Assert.NotEmpty(cut.FindAll("[aria-label='Add item to Paris']"));
        Assert.NotEmpty(cut.FindAll("[aria-label='Add leg to trip']"));
        Assert.NotEmpty(cut.FindAll(".ttl-lane[data-tp-slot-px='26'][data-tp-slot-minutes='30'][data-tp-origin]"));
        Assert.NotEmpty(cut.FindAll($".ttl-lane[data-tp-leg='{legId}']"));
        Assert.Equal("Flight", cut.Find("[data-testid='leg-mode']").TextContent);
        Assert.Contains("ABC123", cut.Find("[data-testid='leg-confirmation']").TextContent, StringComparison.Ordinal);
        Assert.Contains("125", cut.Find("[data-testid='leg-travel-cost']").TextContent, StringComparison.Ordinal);

        Assert.Equal(ExpectedTimelineFocusOrder, FocusOrder(cut.Find(".ttl")));
    }

    [Fact]
    public void Map_KeepsItsLandmarksCanvasAndRefreshControl()
    {
        var map = new TripMapResponse([new TripMapLocation(TripFixtures.WalkItemId, "Walk", "Paris", 48.86, 2.34)]);
        var cut = RenderDetails(view: null, tab: "map", map: map);
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".tp-map-canvas")));

        var section = cut.Find("section[aria-label='Trip map']");
        Assert.False(section.HasAttribute("hidden"));
        Assert.Equal("Trip map", section.QuerySelector("h2")!.TextContent);
        Assert.Equal("Map of trip locations", cut.Find(".tp-map-canvas").GetAttribute("aria-label"));
        Assert.NotNull(cut.Find("button[aria-label='Refresh map']"));
        Assert.Equal("Map", cut.Find("[aria-label='Trip sections'] [aria-current='page']").TextContent);

        Assert.Equal(ExpectedMapFocusOrder, FocusOrder(section));
    }

    [Fact]
    public void TripMapCanvas_CarriesTheTripClass_ButTheFavoritesModalCanvasDoesNot()
    {
        var map = new TripMapResponse([new TripMapLocation(TripFixtures.WalkItemId, "Walk", "Paris", 48.86, 2.34)]);
        var cut = RenderDetails(view: null, tab: "map", map: map);
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".tp-map-canvas")));

        var canvas = cut.Find(".tp-map-canvas");
        Assert.Contains("tp-trip-map", canvas.ClassList);
        Assert.Equal("Map of trip locations", canvas.GetAttribute("aria-label"));

        using var favorites = new BunitContext();
        favorites.JSInterop.Mode = JSRuntimeMode.Loose;
        var modal = favorites.Render<TripPlanner.Web.Components.Favorites.FavoritePlaceMapModal>(parameters => parameters
            .Add(component => component.Name, "Louvre")
            .Add(component => component.Latitude, 48.86)
            .Add(component => component.Longitude, 2.34));
        var modalCanvas = modal.Find(".tp-map-canvas");
        Assert.DoesNotContain("tp-trip-map", modalCanvas.ClassList);
        Assert.Equal("Map showing Louvre", modalCanvas.GetAttribute("aria-label"));
    }

    [Fact]
    public void Map_WithNoLocatableItems_KeepsItsStatusMessageAndRefresh()
    {
        var cut = RenderDetails(view: null, tab: "map", map: new TripMapResponse([]));
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("section[aria-label='Trip map'] [role='status']")));

        Assert.Contains("couldn't place any of this trip's locations", cut.Find("section[aria-label='Trip map'] [role='status']").TextContent, StringComparison.Ordinal);
        Assert.Empty(cut.FindAll(".tp-map-canvas"));
        Assert.NotNull(cut.Find("button[aria-label='Refresh map']"));
    }

    [Fact]
    public void TripsList_KeepsItsScopeSwitchAndPagingHooks()
    {
        Services.AddSingleton<ITripApiClient>(new StubTripApiClient());

        var cut = Render<TripsIndex>();
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("[data-testid='trip-scope-switch']")));

        var scope = cut.Find("nav.trips-scope-switch[aria-label='Trip scope'][data-testid='trip-scope-switch']");
        Assert.Equal(2, scope.QuerySelectorAll("a").Length);
        Assert.Single(scope.QuerySelectorAll("[aria-current='page']"));
    }

    private static TimelineItem TimelineItemOf(Guid id, Guid legId, string title, string color, bool startsOutside) =>
        new(id, legId, "activity", title, null, new DateTime(2026, 9, 1, 10, 0, 0), "UTC",
            new DateTimeOffset(2026, 9, 1, 10, 0, 0, TimeSpan.Zero), null, null, null, color, startsOutside, false, 0);

    private static readonly string[] ExpectedOverviewFocusOrder = [
        "nav:Breadcrumb",
        "a:Home",
        "a:Trips",
        "a:Edit trip",
        "button:Add",
        "a:Leg",
        "a:Item",
        "button:More",
        "a:Share trip",
        "a:Print trip",
        "button:Delete trip",
        "a:Overview",
        "a:Itinerary",
        "a:Map",
        "a:Edit leg Arrival",
        "a:Edit leg Free day",
        "a:Edit leg Departure",
        "button:Refresh trip updates",
        "button:Collapse trip updates",
        "textarea:",
        "button:Add note"
    ];
    private static readonly string[] ExpectedTableFocusOrder = [
        "nav:Breadcrumb",
        "a:Home",
        "a:Trips",
        "a:Edit trip",
        "button:Add",
        "a:Leg",
        "a:Item",
        "button:More",
        "a:Share trip",
        "a:Print trip",
        "button:Delete trip",
        "a:Overview",
        "a:Itinerary",
        "a:Map",
        "a:Add a leg",
        "a:Add a leg",
        "a:Table",
        "a:Timeline",
        "div:Itinerary table",
        "a:Edit leg Arrival",
        "a:Add item to Arrival",
        "button:Toggle items for Arrival",
        "a:Edit item Walk",
        "a:Edit item Dinner",
        "a:Edit leg Free day",
        "a:Add item to Free day",
        "button:Toggle items for Free day",
        "a:Edit leg Departure",
        "a:Edit item Pack",
        "a:Add a leg",
        "a:Edit item Review transfer",
        "a:Add a leg"
    ];
    private static readonly string[] ExpectedTimelineFocusOrder = [
        "a:Paris",
        "a:Add item to Paris",
        "a:Museum",
        "a:Early start (outside leg range)",
        "a:Lyon",
        "a:Add item to Lyon",
        "a:Dinner",
        "a:Unplaced",
        "a:Add leg to trip"
    ];
    private static readonly string[] ExpectedMapFocusOrder = [
        "button:Refresh map"
    ];
}
